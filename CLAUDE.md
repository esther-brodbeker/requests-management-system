# CLAUDE.md

- Read docs/RULES.md first and follow it. Work only on the task ID given in the prompt, from docs/planning.md.
- Keep it simple. No over-engineering (no CQRS, MediatR, microservices).
- Before editing, state the plan. After finishing, summarize what changed and why.
- Ask before adding any NuGet or npm package, and say why.
- Commit and push only after the developer explicitly approves, then report the result (commit id, files, push outcome).
- Never put secrets or real connection strings in the repo.
- Run dotnet build and the tests after changes, and report the real result.
- Do not edit files under docs/ unless the task asks for it.
- Explain non-obvious decisions in plain language.
- Each task has a folder docs/tasks/<ID>-<slug>/ with <ID>-<slug>.spec.md, .implementation-plan.md and .test-plan.md. Before coding a task, write its spec and implementation plan and wait for approval. After coding, record the real test results in the test plan.
