# CLAUDE.md

- Read docs/RULES.md first and follow it. Work only on the task ID given in the prompt, from docs/planning.md.
- Keep it simple. No over-engineering (no CQRS, MediatR, microservices).
- Before editing, state the plan. After finishing, summarize what changed and why.
- Ask before adding any NuGet or npm package, and say why.
- Never run git commit or git push. The developer reviews the diff and commits.
- Never put secrets or real connection strings in the repo.
- Run dotnet build and the tests after changes, and report the real result.
- Do not edit files under docs/ unless the task asks for it.
- Explain non-obvious decisions in plain language.
