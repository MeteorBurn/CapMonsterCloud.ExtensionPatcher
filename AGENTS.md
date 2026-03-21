# AGENTS.md
Repository guidance for agentic coding agents.

## Scope and current state
- Project: `CapMonsterCloud.ExtensionPatcher`
- Solution: `CapMonsterCloud.ExtensionPatcher.sln`
- Main project: `CapMonsterCloud.ExtensionPatcher/CapMonsterCloud.ExtensionPatcher.csproj`
- Runtime target: .NET Framework 4.8
- Package style: `packages.config` + local `packages/`
- Core logic: `CapMonsterCloud.ExtensionPatcher/Program.cs`
- Generated code: `CapMonsterCloud.ExtensionPatcher/Crx3.cs`

## External rule files
- `.cursor/rules/`: not found
- `.cursorrules`: not found
- `.github/copilot-instructions.md`: not found
- This file is the primary rules source for agents.

## Working directory
- Run commands from the repository root (the directory containing `CapMonsterCloud.ExtensionPatcher.sln`)

## Build commands
- Restore: `dotnet restore "CapMonsterCloud.ExtensionPatcher.sln"`
- Build Debug: `dotnet build "CapMonsterCloud.ExtensionPatcher.sln" -c Debug`
- Build Release: `dotnet build "CapMonsterCloud.ExtensionPatcher.sln" -c Release`
- Build project only:
  - `dotnet build "CapMonsterCloud.ExtensionPatcher/CapMonsterCloud.ExtensionPatcher.csproj" -c Debug`

## Run commands
- Run built exe:
  - `"CapMonsterCloud.ExtensionPatcher\\bin\\Debug\\CapMonsterCloud.ExtensionPatcher.exe"`
- Run with API key argument (non-interactive):
  - `"CapMonsterCloud.ExtensionPatcher\\bin\\Debug\\CapMonsterCloud.ExtensionPatcher.exe" "<API_KEY>"`

## Lint and format commands
- No linter is configured in repo (no analyzers/ruleset/editorconfig).
- No formatting tool configuration is present.
- Use Debug build as practical quality gate:
  - `dotnet build "CapMonsterCloud.ExtensionPatcher.sln" -c Debug`

## Test commands
- There are currently no test projects in this repository.
- `dotnet test` does not apply until tests are added.
- If tests are added later:
  - Run all tests:
    - `dotnet test "<test-project>.csproj" -c Debug`
  - Run a single test:
    - `dotnet test "<test-project>.csproj" -c Debug --filter "FullyQualifiedName~Namespace.ClassName.TestName"`

## Safe edit boundaries
- Safe to modify:
  - `CapMonsterCloud.ExtensionPatcher/Program.cs`
  - `CapMonsterCloud.ExtensionPatcher/CapMonsterCloud.ExtensionPatcher.csproj`
  - `CapMonsterCloud.ExtensionPatcher/Properties/AssemblyInfo.cs`
- Treat as generated unless explicitly requested:
  - `CapMonsterCloud.ExtensionPatcher/Crx3.cs`
- Do not commit build output:
  - `bin/`
  - `obj/`

## Code style baseline

### General style
- Keep changes minimal and focused.
- Preserve existing architecture unless refactor is requested.
- Keep methods readable and single-purpose.
- Avoid adding heavy abstractions for small changes.

### Formatting
- Use 4 spaces for indentation.
- Use Allman braces (`{` on new line).
- Keep one statement per line.
- Keep blank lines between logical blocks.
- Keep long expressions wrapped clearly.

### Imports and namespaces
- Place `using` directives at file top.
- Prefer explicit imports over implicit/global patterns.
- Keep aliases only where already established (mostly generated code).
- Keep namespace decisions consistent with touched file.

### Types and naming
- Prefer explicit types when clarity matters.
- Type/member naming:
  - classes/methods/properties: `PascalCase`
  - locals/parameters: `camelCase`
  - private fields: `_camelCase`
  - protocol constants: `UPPER_SNAKE_CASE`
- Keep method visibility explicit when adding new types.

### Control flow
- Preserve current pipeline shape in `Main`:
  - version check
  - download
  - extract
  - modify settings
  - package/sign
  - cleanup
- Prefer guard clauses for invalid inputs.
- Keep side effects explicit and local.

### Error handling
- Fail fast on invalid user input and file state.
- Wrap I/O/network/crypto errors with context.
- Keep user-facing messages concise.
- Keep verbose diagnostics under `#if DEBUG`.
- Preserve cleanup behavior for temporary directories.

### Logging and user messaging
- Existing user-facing messages are mostly Russian.
- Keep language consistent in the area you touch.
- Reuse `WriteSuccess` and `WriteError` for colored output.
- Keep interactive prompts unless user requests headless behavior.

### JSON and text processing
- Prefer structured JSON updates via `JObject`.
- Keep text/regex fallback only for malformed JSON scenarios.
- Avoid fragile string replacements when parser-based update is possible.

### Crypto and binary protocol safety
- Do not alter CRX3 signing data order casually.
- Do not change signature context string unless spec change is confirmed.
- Be careful with little-endian conversions and encoded lengths.
- Verify header/body layout when touching binary write logic.

## Dependencies and project file rules
- Keep `packages.config` and `.csproj` references synchronized.
- For new package dependencies in this legacy project format:
  - add `<package ... />` in `packages.config`
  - add matching `<Reference>` and `HintPath` in `.csproj`
- Avoid migrating to SDK-style `.csproj` unless requested.

## Validation checklist after edits
- Run Debug build and confirm success.
- Run Release build and confirm success.
- Check for newly introduced warnings and mention them.
- Confirm output exe exists in `bin/<Configuration>/`.
- If behavior changed, do one manual run with test argument.
- Ensure no unintended edits in generated protobuf code.

## Agent change policy
- Do not rename solution/project paths unless explicitly requested.
- Do not remove interactive `Console.ReadKey()` behavior without request.
- Do not introduce new secrets or commit key material.
- Do not edit machine-local IDE metadata unless task requires it.
- Keep diffs easy to review and explain.
