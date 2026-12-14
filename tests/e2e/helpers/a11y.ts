import AxeBuilder from '@axe-core/playwright';
import { expect, type Page } from '@playwright/test';
import { createA11yHelpers, type A11yOptions, type AxeViolationPartition as BaseAxeViolationPartition } from '../../../references/Hexalith.Builds/Tools/e2e/a11y';

export type { A11yOptions };
export type AxeViolation = Awaited<ReturnType<AxeBuilder['analyze']>>['violations'][number];
export type AxeViolationPartition = BaseAxeViolationPartition<AxeViolation>;
export const { expectNoBlockingAxeViolations, partitionAxeViolations } = createA11yHelpers<Page, AxeViolation>({ createBuilder: (page) => new AxeBuilder({ page }), expect, defaultTags: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'] });
