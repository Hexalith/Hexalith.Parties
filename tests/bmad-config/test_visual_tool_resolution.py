"""Exercise visual-tool configuration through layered loading and template rendering."""

import json
import sys
import tempfile
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parents[2] / "_bmad" / "scripts"
sys.path.insert(0, str(SCRIPTS))

from render_skill import RenderError, render


class VisualToolResolutionTests(unittest.TestCase):
    def setUp(self):
        directory = tempfile.TemporaryDirectory()
        self.addCleanup(directory.cleanup)
        self.root = Path(directory.name)
        self.skill = self.root / "skills" / "visual-example"
        self.skill.mkdir(parents=True)
        (self.skill / "workflow.md").write_text(
            "Tools: {{ config.modules.cis.visual_tools }}\n", encoding="utf-8"
        )
        self.paths = [
            self.root / "_bmad/config.toml",
            self.root / "_bmad/custom/config.toml",
            self.root / "_bmad/custom/config.user.toml",
        ]
        self.paths[-1].parent.mkdir(parents=True)

    def test_json_string_survives_each_layer_and_renders_without_array_coercion(self):
        for index, path in enumerate(self.paths):
            with self.subTest(layer=index):
                expected = ["mermaid", f"layer-{index}"]
                scalar = json.dumps(expected)
                path.write_text(f"[modules.cis]\nvisual_tools = '{scalar}'\n", encoding="utf-8")
                entry = render(self.root, self.skill, include_workspace=False)
                self.assertEqual(entry.read_text(encoding="utf-8"), f"Tools: {scalar}\n")
                manifest = json.loads(entry.with_name("manifest.json").read_text(encoding="utf-8"))
                rendered = manifest["inputs"]["resolved_values"]["config.modules.cis.visual_tools"]
                self.assertEqual(rendered, scalar)
                self.assertEqual(json.loads(rendered), expected)

    def test_array_is_not_a_supported_scalar_template_input(self):
        self.paths[0].write_text('[modules.cis]\nvisual_tools = ["mermaid"]\n', encoding="utf-8")
        with self.assertRaisesRegex(RenderError, "must be a string, got list"):
            render(self.root, self.skill, include_workspace=False)
