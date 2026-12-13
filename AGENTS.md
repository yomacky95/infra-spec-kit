# InfraSpecKit — Agent Instructions

## Project Mission

InfraSpecKit provides AI-ready infrastructure specifications, deterministic validation, human-readable documentation, and infrastructure configuration testing from declarative YAML.

YAML is the source of truth. Generated Excel, HTML, and test reports are derived artifacts.

## Before Starting Work

- Read this file.
- Review docs/roadmap.md and docs/development-status.md.
- Review the relevant GitHub Issue and architecture documentation.
- Use GitHub Issues for acceptance criteria and progress. Find links in docs/roadmap.md.
- Check the current branch, Git status, and existing implementation.
- Do not overwrite unrelated user changes.

## Architecture

- Use C# and .NET 10.
- Keep domain logic independent of Azure, CLI, and reporting libraries.
- Support new resource types through YAML without C# changes by default. Document any necessary resource-specific exception in an ADR.
- Keep basic validation, rendering, and generic comparison usable without catalogs. Test with a fictional type as well as the Storage Account sample.
- Keep API constraints, display metadata, and organization policies separate. Report uncovered paths in partial catalogs. Never silently select a different API version or ignore invalid catalogs.
- Protect sensitive values even when catalog metadata is absent.
- Keep validation, resource collection, comparison, and rendering separate.
- Avoid unnecessary abstractions and premature optimization.
- Prefer small, independently testable components.

## Specification Rules

- Treat YAML as the source of truth.
- Maintain JSON Schema alongside specification changes.
- Reject duplicate keys and malformed specifications.
- Distinguish missing properties, null, false, zero, and empty strings.
- Define deterministic comparison semantics.
- Do not silently ignore validation or collection errors.
- Keep machine-readable output compatible with its documented schema.

## Azure Safety

- Infrastructure access must be read-only by default.
- Do not deploy, modify, or delete Azure resources.
- Do not retrieve or expose secrets.
- Prefer explicit resource IDs and API versions.
- Use mocked or recorded responses in default automated tests.
- Do not require cloud credentials for ordinary CI.

## Testing

- Add or update tests for behavioral changes.
- Cover successful, invalid, and boundary-case inputs.
- Run build and relevant tests before reporting completion.
- Never claim a test passed unless it was actually executed.
- Record blocked or unavailable verification explicitly.

## Git Workflow

- Prefer one logical Issue per branch.
- Use Conventional Commits.
- Do not commit secrets, local configuration, generated reports, or sensitive Azure responses.
- Do not force-push or rewrite shared history.
- Do not create external repositories, push changes, publish releases, or modify infrastructure without authorization.
- Verify .NET Tool and self-contained single-file packages against the same CLI contract. Keep artifact generation separate from publication.

## Documentation

- Update relevant documentation when behavior changes.
- At every release, follow [the release checklist](docs/tag-release.md). Prepare the bundled README and CHANGELOG before tagging. Immediately after verifying both public downloads, update README.md, docs/tutorial.md, .agents/skills/use-infraspeckit/SKILL.md and CHANGELOG.md together in the same release cycle. Keep public examples on the last verified release until then.
- Record significant architectural decisions in docs/adr/.
- Update docs/development-status.md after each completed development task.
- Keep AGENTS.md concise and focused on durable instructions.

## NuGet Dependencies

- For package additions, upgrades, removals, and transitive changes, follow [.agents/skills/update-nuget-notices/SKILL.md](.agents/skills/update-nuget-notices/SKILL.md).
- Review the exact package licenses and notices. Update docs/dependencies.md and THIRD-PARTY-NOTICES.md in the same change and run `pwsh -File scripts/Sync-DependencyDocs.ps1` after restore.

## Completion Criteria

A task is complete when:

- The agreed acceptance criteria are satisfied.
- The implementation builds successfully.
- Relevant tests pass.
- Documentation is updated.
- Security and compatibility implications are considered.
- Remaining limitations are documented.

At the end of each task, summarize:

1. Implemented changes
2. Modified files
3. Verification results
4. Architectural decisions
5. Known limitations
6. Git status
7. Recommended next task
