import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { mkdtemp, mkdir, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import path from 'node:path';
import { test } from 'node:test';
import { pathToFileURL } from 'node:url';
import { qualifyFrontComposerAssets } from '../helpers/frontcomposer-assets.ts';

const assets = ['js/fc-focus.js', 'js/fc-keyboard.js', 'js/fc-download.js', 'css/fc-shell.css'];

async function fixture(version, mismatch, check, options = {}) {
  const {
    eol = '\n',
    packageDirectoryVersion = version,
    sourceMetadata,
    stageSourceRoot = false,
  } = options;
  const root = await mkdtemp(path.join(tmpdir(), 'parties-asset-guard-'));
  try {
    const sourceRoot = path.join(root, 'source-root');
    if (stageSourceRoot) {
      for (const asset of assets) {
        const selected = path.join(sourceRoot, 'src/Hexalith.FrontComposer.Shell/wwwroot', asset);
        await mkdir(path.dirname(selected), { recursive: true });
        await writeFile(selected, `selected ${packageDirectoryVersion} ${asset}`);
      }
    }
    const resolvedSourceMetadata = typeof sourceMetadata === 'function'
      ? sourceMetadata(sourceRoot)
      : (sourceMetadata ?? `false${eol}package${eol}${eol}`);
    await writeFile(path.join(root, 'Hexalith.Parties.UI.source-metadata.txt'), resolvedSourceMetadata);
    const packages = path.join(root, 'packages');
    await writeFile(path.join(root, 'Hexalith.Parties.UI.package-metadata.txt'), `${version}${eol}${packages}${eol}`);
    for (const asset of assets) {
      const selected = path.join(packages, 'hexalith.frontcomposer.shell', packageDirectoryVersion, 'staticwebassets', asset);
      await mkdir(path.dirname(selected), { recursive: true });
      await writeFile(selected, `selected ${packageDirectoryVersion} ${asset}`);
    }
    let requests = 0;
    const page = { request: { get: async url => {
      requests++;
      const asset = url.replace('/_content/Hexalith.FrontComposer.Shell/', '');
      return { ok: () => true, body: async () => Buffer.from(asset === mismatch ? 'foreign served bytes' : `selected ${packageDirectoryVersion} ${asset}`) };
    } } };
    const attachments = [];
    const info = { attach: async (name, value) => attachments.push({ name, ...value }) };
    await check(() => qualifyFrontComposerAssets(page, info, pathToFileURL(root + path.sep)), () => requests, attachments);
  } finally { await rm(root, { recursive: true, force: true }); }
}

for (const version of ['5.0.0', '6.0.0', '6.0.1', '6.1.0', '6.2.0', '6.4.0', '6.5.0', '6.6.0', '6.6.1', '6.6.2']) {
  test(`exact ${version} compares all served assets and retains hashes`, async () => {
    await fixture(version, null, async (qualify, requests, attachments) => {
      assert.equal(await qualify(), 'package');
      assert.equal(requests(), 4);
      const receipt = JSON.parse(attachments[0].body);
      assert.equal(receipt.version, version);
      assert.equal(receipt.assets.length, 4);
      for (const [index, asset] of assets.entries()) {
        assert.equal(receipt.assets[index].sha256, createHash('sha256').update(`selected ${version} ${asset}`).digest('hex'));
      }
    });
  });
}

test('exact 6.6.2 accepts CRLF metadata line endings and retains hashes', async () => {
  await fixture('6.6.2', null, async (qualify, requests, attachments) => {
    assert.equal(await qualify(), 'package');
    assert.equal(requests(), 4);
    const receipt = JSON.parse(attachments[0].body);
    assert.equal(receipt.version, '6.6.2');
    assert.equal(receipt.assets.length, 4);
    for (const [index, asset] of assets.entries()) {
      assert.equal(receipt.assets[index].sha256, createHash('sha256').update(`selected 6.6.2 ${asset}`).digest('hex'));
    }
  }, { eol: '\r\n' });
});

for (const version of ['4.9.9', '5.0.1', '6.0.2', '6.3.0', '6.4.1', '6.5.1', '6.6.3', '6.6.2-beta.1', '6.6.2+foreign', '6.6.2.0', ' 6.6.2', '\t6.6.2', '6.6.2 ', '6.6.1-beta.1', '6.6.1+foreign', '6.6.0-beta.1', '6.5.0-beta.1', '6.0.1-beta.1', '6.4.0-beta.1', '6.0.1+foreign', '7.0.0']) {
  test(`unqualified ${version} refuses before served-asset access`, async () => {
    await fixture(version, null, async (qualify, requests, attachments) => {
      await assert.rejects(qualify, /The selected FrontComposer package version must be qualified/);
      assert.equal(requests(), 0);
      assert.equal(attachments.length, 0);
    }, { packageDirectoryVersion: version.trim() });
  });
}

for (const [label, prefix] of [['leading space', ' '], ['leading tab', '\t'], ['leading newline', '\n']]) {
  test(`source metadata with ${label} before true does not bypass package version qualification`, async () => {
    await fixture('6.6.3', null, async (qualify, requests, attachments) => {
      await assert.rejects(qualify, /The selected FrontComposer package version must be qualified/);
      assert.equal(requests(), 0);
      assert.equal(attachments.length, 0);
    }, {
      stageSourceRoot: true,
      sourceMetadata: sourceRoot => `${prefix}true\nsource\n${sourceRoot}\n`,
    });
  });
}

for (const version of ['6.0.1', '6.6.2']) {
  for (const asset of assets) {
    test(`${version} refuses mismatched served ${asset}`, async () => {
      await fixture(version, asset, async (qualify, _requests, attachments) => {
        await assert.rejects(qualify, /Served package bytes/);
        assert.equal(attachments.length, 0);
      });
    });
  }
}
