---
name: unity-documentation
description: Use to maintain Hearthvale project knowledge, AI guides, setup reports, evidence indexes, and usage documentation based on verified facts.
metadata:
  short-description: Maintain project knowledge
---

# Unity Documentation

## Trigger

Use for project guides, architecture notes, toolchain docs, setup reports, evidence indexes, or workflow instructions.

## Documentation Map

- AGENTS.md: enforceable repository behavior.
- docs/ROADMAP.md: current stage and milestones, only updated with approval.
- docs/GDD.md: game requirements.
- docs/TDD.md: technical design.
- docs/DECISIONS.md: approved decisions.
- docs/AI/: current environment, architecture, workflows, toolchain, troubleshooting, setup evidence, and daily usage.
- openspec/: approved feature changes and formal specs.

## Workflow

1. Identify the source of truth for each statement.
2. Use actual versions, paths, commands, test results, logs, and screenshots.
3. Update the narrowest document; do not duplicate phase status across general docs.
4. Keep secrets, API keys, private cognition, and runtime saves out of documentation.
5. Link evidence files rather than inventing summaries.
6. Mark verified, unverified, and blocked items separately.
7. Re-read for contradictions with AGENTS.md, roadmap, TDD, decisions, and specs.
8. Report files changed and the verification used.

## Rules

- Do not rewrite historical evidence.
- Do not describe a configuration as working until a real connection or command succeeded.
- Do not hardcode current Change names in long-term architecture documents.
- Keep setup commands copyable and Windows PowerShell compatible.
- Prefer concise tables and operational checklists over generic tutorials.

## Acceptance

- Statements are traceable to project files or executed commands.
- Paths and versions match the current environment.
- Unknowns and manual steps are explicit.
- No sensitive data is included.
