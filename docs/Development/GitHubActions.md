
# GitHub Actions

## 1. Overview

Twain uses GitHub Actions to support automated
software development, build validation, testing,
application publishing, and release distribution.

GitHub Actions provides infrastructure for
executing repeatable development and release
operations in response to repository events
and manually initiated workflows.

The principal objectives of GitHub Actions
within Twain include:

- Automated solution builds.
- Automated regression testing.
- Dependency restoration.
- Build configuration validation.
- Application publishing.
- Version information generation.
- Release asset generation.
- Velopack package generation.
- Release distribution.
- Build and release reproducibility.
- Early identification of regressions.
- Reduced manual release preparation.
- Improved development consistency.

GitHub Actions complements local development
and validation rather than replacing them.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Technology | GitHub Actions |
| Provider | GitHub |
| Category | Continuous Integration and Continuous Delivery |
| Configuration Format | YAML |
| Workflow Directory | .github/workflows |
| Documentation | https://docs.github.com/actions |
| Action Marketplace | https://github.com/marketplace?type=actions |
| Source Control | Git |
| Repository Hosting | GitHub |
| Twain Target Framework | .NET 10 |
| Testing Framework | NUnit |
| Versioning Technology | Nerdbank.GitVersioning |
| Distribution Technology | Velopack |
| Current Distribution Platform | Windows |

### 2.1. Principal Components

| Component | Purpose |
|-----------|---------|
| Workflow | Defines an automated process. |
| Event | Initiates an applicable workflow. |
| Job | Represents a group of workflow operations. |
| Step | Represents an individual job operation. |
| Action | Provides reusable workflow functionality. |
| Runner | Provides the environment in which jobs execute. |
| Artifact | Represents generated files retained from a workflow. |
| Cache | Stores reusable data between applicable workflow executions. |
| Secret | Provides protected configuration information. |
| Variable | Provides non-sensitive configuration information. |
| Environment | Defines deployment configuration and applicable protections. |
| Matrix | Defines multiple job configuration combinations. |
| Permission | Controls workflow access to repository resources. |
| Expression | Provides conditional and dynamic workflow configuration. |

### 2.2. Workflow Configuration

GitHub Actions workflows are defined using
YAML configuration files.

The authoritative Twain workflow definitions
are maintained within:

    .github/workflows/

This document describes the intended workflow
architecture and maintenance practices.

The workflow files remain authoritative for
the exact implemented configuration.

---

## 3. Licensing and Service Considerations

GitHub Actions is provided as a GitHub service
subject to applicable GitHub terms and usage
requirements.

Individual actions may have independent
licensing and distribution requirements.

Relevant considerations include:

- GitHub service terms.
- GitHub Actions usage limits.
- Hosted runner availability.
- Artifact storage limits.
- Cache storage limits.
- Third-party action licensing.
- Third-party action security.
- Dependency licensing.
- Generated application licensing.

The use of GitHub Actions does not change
Twain's existing software licensing or
historical attribution obligations.

Third-party actions and dependencies should
be reviewed before adoption.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Origins

Twain originated from the AutoWikiBrowser
codebase.

Historical build and release infrastructure
was associated with the original project
architecture and development environment.

As Twain has evolved, its build and release
requirements have changed significantly.

### 4.2. Modernization

Twain's modernization has introduced:

- SDK-style .NET projects.
- Migration from .NET Framework.
- Migration to .NET 8.
- Subsequent migration to .NET 10.
- Avalonia desktop presentation.
- NUnit 4 automated testing.
- Roslyn compilation infrastructure.
- Nerdbank.GitVersioning.
- Velopack distribution.
- Modern application publishing.
- Incremental release development.
- Automated release preparation.

These changes require build and release
infrastructure appropriate to the current
application architecture.

### 4.3. Independent Repository

Twain transitioned from its historical
AutoWikiBrowser fork relationship to an
independent GitHub repository in January 2027.

The transition established Twain as an
independently maintained project while
preserving its historical development origins.

Repository independence allows Twain to
maintain its own:

- Development priorities.
- Branching practices.
- Release schedule.
- Workflow configuration.
- Repository permissions.
- Issue management.
- Dependency management.
- Distribution infrastructure.
- Project documentation.

Historical source attribution and licensing
requirements remain applicable.

### 4.4. Repository Transition Validation

Repository transitions should include
validation of:

- Repository history.
- Branch availability.
- Release availability.
- Version tags.
- Workflow definitions.
- Workflow permissions.
- Repository secrets.
- Repository variables.
- Release asset availability.
- Application update functionality.

Successful repository detachment does not
independently guarantee that every automated
workflow remains correctly configured.

---

## 5. Twain Automation Architecture

### 5.1. Principal Technologies

| Technology | Responsibility |
|------------|----------------|
| Git | Source control and development history. |
| GitHub | Repository hosting and release distribution. |
| GitHub Actions | Automated workflow execution. |
| .NET SDK | Dependency restoration, compilation, testing, and publishing. |
| NUnit | Automated regression testing. |
| Nerdbank.GitVersioning | Git-based application version generation. |
| Velopack | Application packaging and update distribution. |
| GitHub Releases | Published release information and distribution assets. |

### 5.2. Conceptual Architecture

```mermaid
flowchart TD
    A[Source Code Changes]
    B[Git Repository]
    C[GitHub Actions]
    D[Restore Dependencies]
    E[Build Solution]
    F[Execute Tests]
    G{Validation Successful?}
    H[Report Failure]
    I[Generate Version Information]
    J[Publish Application]
    K[Generate Velopack Packages]
    L[Prepare Release Assets]
    M[GitHub Release]
    N[Twain Application Updater]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G -->|No| H
    G -->|Yes| I
    I --> J
    J --> K
    K --> L
    L --> M
    M --> N
```

This diagram represents the conceptual
build and release lifecycle.

Individual Twain workflows may implement
these responsibilities through separate
jobs, workflows, or manually controlled
release operations.

### 5.3. Separation of Responsibilities

Build and release automation should
distinguish between:

- Source control management.
- Dependency restoration.
- Application compilation.
- Automated testing.
- Version generation.
- Application publishing.
- Application packaging.
- Release publication.
- Application update discovery.

A failure in one responsibility should
be identifiable without requiring
investigation of the entire release
infrastructure.

---

## 6. Workflow Organization

### 6.1. Workflow Directory

GitHub Actions workflow definitions are
maintained in:

    .github/workflows/

Workflow filenames should clearly
communicate their intended purpose.

### 6.2. Workflow Categories

Potential Twain workflow categories include:

| Category | Responsibility |
|----------|----------------|
| Continuous Integration | Validate source code changes. |
| Build Validation | Confirm successful application compilation. |
| Regression Testing | Execute automated tests. |
| Application Publishing | Generate publishable application files. |
| Release Packaging | Generate installation and update packages. |
| Release Distribution | Prepare or publish GitHub release assets. |
| Dependency Maintenance | Validate applicable dependency updates. |
| Security Analysis | Identify applicable security concerns. |
| Documentation Validation | Validate documentation where practical. |
| Repository Maintenance | Perform approved repository maintenance operations. |

These categories describe possible workflow
responsibilities rather than an inventory
of currently implemented Twain workflows.

### 6.3. Workflow Naming

Workflow names should:

- Clearly identify their purpose.
- Remain distinguishable in GitHub.
- Avoid unnecessary abbreviations.
- Identify release-specific responsibilities.
- Remain consistent with project terminology.

### 6.4. Workflow Maintainability

Workflow configuration should avoid:

- Unnecessary duplication.
- Excessive conditional complexity.
- Undocumented environment assumptions.
- Hard-coded sensitive information.
- Unnecessary repository permissions.
- Uncontrolled dependency versions.
- Unnecessary coupling between unrelated jobs.

---

## 7. Workflow Triggers

### 7.1. Overview

GitHub Actions workflows may be initiated
by repository events or manual requests.

Trigger selection should reflect the
purpose and risk of the workflow.

### 7.2. Common Triggers

| Trigger | Purpose |
|---------|---------|
| push | Execute following applicable repository changes. |
| pull_request | Validate proposed repository changes. |
| workflow_dispatch | Allow authorized manual execution. |
| release | Respond to applicable release events. |
| schedule | Execute recurring maintenance operations. |
| workflow_call | Execute a reusable workflow. |
| workflow_run | Respond to another workflow's execution. |

Not every trigger is appropriate for
every workflow.

### 7.3. Continuous Integration Triggers

Continuous integration should generally
validate applicable source code changes
before they become part of a release.

Relevant changes include:

- Application source code.
- Project files.
- Solution files.
- Dependency configuration.
- Automated tests.
- Build configuration.
- Workflow configuration.
- Embedded application resources.

### 7.4. Release Triggers

Release workflows should execute only
under clearly defined release conditions.

Potential release conditions include:

- Authorized manual execution.
- Approved version tags.
- Approved release events.
- Designated release branches.
- Explicit release preparation operations.

Routine development commits should not
unintentionally publish production releases.

### 7.5. Documentation Changes

Documentation-only changes may not require
every application build and packaging
operation.

Path filtering may reduce unnecessary
workflow execution.

However, path filtering should not
accidentally exclude documentation or
configuration files that affect application
builds or distribution.

---

## 8. Branching and Release Development

### 8.1. Main Branch

The main branch represents Twain's
principal development baseline.

Changes merged into the main branch
should maintain an appropriately
validated application state.

### 8.2. Release Development Branches

Twain uses incremental development
cycles associated with planned
application releases.

Release development branches allow
changes to be prepared and validated
before integration into the main
development baseline.

Branch naming should remain consistent
with established project practices.

### 8.3. Incremental Commits

Twain development favors small,
descriptive commits representing
individually understandable changes.

Benefits include:

- Improved change traceability.
- Simplified regression investigation.
- Improved code review.
- Easier rollback.
- Improved release note preparation.
- Improved workflow failure investigation.

### 8.4. Branch Validation

Applicable development branches should
remain subject to appropriate build
and regression testing.

Workflow configuration should not
assume that all development occurs
directly on the main branch.

### 8.5. Release Integration

Before completing a release:

1. Confirm the intended development branch.
2. Confirm the intended application version.
3. Complete applicable local validation.
4. Review outstanding workflow failures.
5. Integrate the intended changes.
6. Validate the resulting main branch.
7. Confirm the intended release commit.
8. Generate the applicable release assets.
9. Review the generated release.
10. Validate installation and updating.

### 8.6. Branch Protection

GitHub branch protection rules and
repository rulesets may provide
additional development safeguards.

Potential safeguards include:

- Required successful status checks.
- Restricted force pushes.
- Restricted branch deletion.
- Required review where appropriate.
- Controlled release publication.
- Protection of designated branches.

The appropriate configuration should
reflect Twain's development and
contributor requirements.

---

## 9. Workflow Runners

### 9.1. Overview

A runner provides the execution
environment for a GitHub Actions job.

GitHub Actions supports GitHub-hosted
and self-hosted runners.

### 9.2. GitHub-hosted Runners

GitHub-hosted runners provide
managed execution environments.

Potential advantages include:

- Reduced infrastructure maintenance.
- Clean job environments.
- Standardized development tools.
- Integrated workflow logging.
- Multiple operating system options.
- Simplified automated validation.

### 9.3. Self-hosted Runners

Self-hosted runners provide
project-controlled execution
environments.

Potential advantages include:

- Specialized hardware.
- Custom development environments.
- Controlled installed dependencies.
- Specialized integration testing.
- Access to approved internal resources.

Potential disadvantages include:

- Infrastructure maintenance.
- Security responsibilities.
- Environment configuration drift.
- Persistent state between jobs.
- Additional access control requirements.

Self-hosted runners should not be
introduced without a demonstrated
development requirement.

### 9.4. Operating System Selection

| Runner Platform | Potential Twain Responsibility |
|-----------------|--------------------------------|
| Windows | Current application builds, testing, publishing, and packaging. |
| Linux | Future cross-platform builds and applicable platform-independent tests. |
| macOS | Future macOS builds, testing, and distribution validation. |

Windows remains the principal platform
for Twain's current distributed
desktop application.

The inclusion of Linux and macOS
does not establish current support
for those platforms.

### 9.5. Runner Version Selection

Runner image selection should balance:

- Environment stability.
- Tool availability.
- Security maintenance.
- .NET SDK compatibility.
- Native dependency compatibility.
- Reproducibility.
- Maintenance requirements.

Changes to runner images should
be evaluated when they materially
affect build or release behavior.

---

## 10. Development Environment Initialization

### 10.1. Overview

Automated workflows should establish
the development environment required
to build Twain.

Relevant components include:

- Git.
- .NET SDK.
- NuGet infrastructure.
- Required .NET workloads.
- Versioning tools.
- Packaging tools.
- Applicable native build dependencies.

### 10.2. Source Checkout

Workflow execution should retrieve
the intended source code revision.

The selected checkout configuration
should account for:

- Branch identity.
- Commit identity.
- Version tags.
- Repository history.
- Submodules, if applicable.
- Version generation requirements.

### 10.3. .NET SDK Configuration

The workflow should use a .NET SDK
compatible with Twain's target
framework and development requirements.

Twain currently targets .NET 10.

Where applicable, SDK configuration
should remain consistent with the
repository's global.json configuration.

SDK selection should not rely solely
on whichever SDK happens to be
preinstalled on the runner.

### 10.4. Development Tool Versions

Development tool versions should
be explicitly controlled where
practical.

Relevant tools may include:

- .NET SDK.
- Nerdbank.GitVersioning tools.
- Velopack command-line tools.
- Additional build utilities.

Uncontrolled tool upgrades may
introduce unexpected workflow
behavior.

### 10.5. Environment Verification

Workflow logs should provide
sufficient information to identify
the relevant execution environment.

Potential diagnostic commands include:

```powershell
dotnet --info
git --version
git rev-parse HEAD
```

Additional environment information
may be collected where useful.

Sensitive configuration values
must not be exposed in workflow logs.

---

## 11. Dependency Restoration

### 11.1. Overview

Dependency restoration retrieves
the packages required by the
Twain solution.

An illustrative restoration command is:

```powershell
dotnet restore
```

The actual workflow should identify
the appropriate solution or project
when required.

### 11.2. Dependency Sources

Dependency restoration should use
approved package sources.

Relevant considerations include:

- NuGet package availability.
- Package source configuration.
- Package source authentication.
- Package source mapping.
- Dependency version consistency.
- Package integrity.
- Dependency licensing.
- Dependency security.

### 11.3. Dependency Version Management

Dependency versions should be
controlled through the applicable
repository configuration.

Potential configuration locations
include:

- Project files.
- Directory.Build.props.
- Directory.Packages.props.
- NuGet.config.
- Package lock files.

These files should only be
documented as implemented when
their presence has been verified.

### 11.4. Restoration Failures

Potential restoration failures include:

- Unavailable package sources.
- Incorrect package versions.
- Incompatible target frameworks.
- Authentication failures.
- Network failures.
- Package source configuration errors.
- Dependency resolution conflicts.

Restoration failures should remain
distinguishable from compilation
and testing failures.

---

## 12. Solution Compilation

### 12.1. Overview

Automated compilation validates
the current Twain solution.

An illustrative compilation command is:

```powershell
dotnet build --configuration Release --no-restore
```

This example assumes dependency
restoration has already completed.

### 12.2. Solution Projects

The current Twain solution includes
the following principal projects:

| Project | Responsibility |
|---------|----------------|
| Twain.Core | Core application and MediaWiki functionality. |
| Twain.CustomModules | Custom module infrastructure. |
| Twain.Desktop | Desktop application hosting. |
| Twain.Diagnostics | Application diagnostic infrastructure. |
| Twain.Tests | Automated regression testing. |
| Twain.UI | Avalonia presentation and user interaction. |

The authoritative solution inventory
is maintained in the Twain repository.

### 12.3. Build Configurations

Relevant build configurations include:

| Configuration | General Purpose |
|---------------|-----------------|
| Debug | Local development and investigation. |
| Release | Release preparation and distribution validation. |

Release workflows should validate
the configuration intended for
application distribution.

### 12.4. Compiler Diagnostics

Build validation should identify:

- Compiler errors.
- Compiler warnings.
- Analyzer diagnostics.
- Dependency compatibility warnings.
- Target framework compatibility warnings.
- Resource generation failures.
- Native dependency failures.

Warning management should remain
consistent with Twain's code
quality practices.

### 12.5. Build Failure Handling

Compilation failures should prevent
dependent release operations from
proceeding.

A workflow must not publish a
production release based on an
unsuccessful application build.

---

## 13. Automated Testing

### 13.1. Overview

Twain uses NUnit for automated
regression testing.

Automated testing provides an
important safeguard against
unintended behavior changes.

An illustrative testing command is:

```powershell
dotnet test --configuration Release --no-build --no-restore
```

This example assumes that the
appropriate test projects have
already been restored and built.

### 13.2. Test Coverage Areas

Relevant automated testing areas
include:

- Wikitext parsing.
- General Fixes.
- Reference processing.
- Article Alerts.
- Wikilink analysis.
- Redirect resolution.
- List providers.
- Find and Replace.
- Custom module compilation.
- CAPTCHA request handling.
- MediaWiki API functionality.
- Profile management.
- Configuration persistence.
- Editing session behavior.
- Processing cancellation.

### 13.3. Test Results

Workflow execution should provide
sufficient information to identify:

- Total executed tests.
- Successful tests.
- Failed tests.
- Skipped tests.
- Test execution duration.
- Applicable failure details.

Test results may be retained as
workflow artifacts where useful.

### 13.4. Test Result Files

The .NET test infrastructure
supports generation of test result
files.

An illustrative command is:

```powershell
dotnet test --configuration Release --logger trx
```

Test result files may support:

- Regression investigation.
- Test reporting.
- Historical comparison.
- Failure diagnostics.
- Automated reporting.

### 13.5. Test Failure Handling

Failed regression tests should
prevent dependent release operations
from proceeding.

Tests should not be disabled
solely to allow an unsuccessful
release workflow to complete.

Any intentionally skipped test
should have an appropriate
technical justification.

### 13.6. Manual Validation

Automated tests do not replace
manual validation of:

- Application startup.
- Avalonia presentation.
- Monaco Editor integration.
- WebView2 initialization.
- Article preview.
- Article difference presentation.
- Keyboard interaction.
- Workspace behavior.
- Application installation.
- Application updating.

Additional information is available
in:

[NUnit.md](NUnit.md)

---

## 14. Version Generation

### 14.1. Overview

Twain uses Nerdbank.GitVersioning
to generate application version
information from repository
configuration and Git history.

### 14.2. Version Configuration

The authoritative version
configuration is maintained in
the applicable repository version
configuration files.

Relevant information may include:

- Major version.
- Minor version.
- Patch version.
- Prerelease identifiers.
- Git commit identity.
- Version height.
- Public release configuration.

### 14.3. Git History Requirements

Git-based version generation
may depend on repository history.

Shallow source checkouts can
affect version calculation when
required history is unavailable.

Workflow checkout configuration
should satisfy Nerdbank.GitVersioning
requirements.

An illustrative checkout configuration
is:

```yaml
- name: Checkout source
  uses: actions/checkout@v4
  with:
    fetch-depth: 0
```

The action version shown is
illustrative and should not be
interpreted as Twain's verified
current action version.

### 14.4. Version Consistency

The intended release version
should remain consistent across:

- Application assembly information.
- Application About window.
- Published application.
- Velopack package metadata.
- Release tags.
- GitHub release information.
- Release notes.
- Application update discovery.

These representations may use
different formatting conventions
while identifying the same release.

### 14.5. Version Verification

Release preparation should verify
that the generated application
version corresponds to the intended
source code revision.

A version configuration change
should not unintentionally produce
a release from an obsolete commit.

Additional information is available
in:

[Nerdbank.GitVersioning.md](Nerdbank.GitVersioning.md)

---

## 15. Application Publishing

### 15.1. Overview

Application publishing generates
the files required for application
distribution.

Publishing is distinct from
ordinary solution compilation.

### 15.2. Current Distribution Objectives

Twain's current Windows distribution
objectives include:

- Self-contained application deployment.
- Windows x64 compatibility.
- Appropriate single-file publishing
  configuration.
- Required application resources.
- Required native dependencies.
- Velopack-compatible packaging.

The authoritative publishing
configuration is maintained in
the applicable project and workflow
files.

### 15.3. Illustrative Publishing Command

An illustrative publishing command is:

```powershell
dotnet publish Twain.Desktop/Twain.Desktop.csproj `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output ./publish
```

This command demonstrates the
general publishing process.

It is not a replacement for the
verified Twain publishing configuration.

Additional project properties and
publishing arguments may be required.

### 15.4. Published Application Resources

Published application validation
should consider:

- Application executable.
- Managed assemblies.
- Native dependencies.
- .NET runtime components.
- Avalonia resources.
- Monaco Editor resources.
- WebView2 integration components.
- Application configuration.
- Licensing information.
- Third-party notices.

### 15.5. Publishing Validation

Successful compilation does not
independently establish successful
application publishing.

Published application validation
should confirm that the application:

- Starts successfully.
- Initializes its presentation infrastructure.
- Loads required resources.
- Supports article editing.
- Supports applicable wiki communication.
- Provides expected application functionality.
- Supports the intended update infrastructure.

### 15.6. Distribution Size

Published application size should
be monitored where practical.

Distribution size may be affected by:

- Self-contained runtime deployment.
- Native dependencies.
- Embedded browser components.
- Application resources.
- Dependency duplication.
- Legacy framework dependencies.
- Debugging information.
- Publishing configuration.

Published application size optimization
remains a separate development
workstream.

---

## 16. Velopack Packaging

### 16.1. Overview

Twain uses Velopack to support
application installation and
incremental application updating.

GitHub Actions provides infrastructure
for executing applicable Velopack
packaging operations.

### 16.2. Packaging Inputs

Velopack packaging may require:

- Published application files.
- Application package identifier.
- Application version.
- Application executable identity.
- Distribution channel.
- Application metadata.
- Previous release information.
- Installation configuration.

### 16.3. Packaging Outputs

Applicable Velopack outputs may
include:

- Application installers.
- Full application packages.
- Delta update packages.
- Release metadata.
- Update feed information.
- Portable distribution assets.

The actual generated assets depend
on the selected Velopack version
and packaging configuration.

### 16.4. Previous Release Information

Delta package generation may
require access to appropriate
previous release packages.

Release automation should account
for:

- Previous release availability.
- Release channel compatibility.
- Package identity.
- Application version ordering.
- Package metadata consistency.

### 16.5. Packaging Validation

Packaging validation should confirm:

- The intended application was packaged.
- The intended version was packaged.
- Required files are present.
- Release metadata is consistent.
- Installation assets are available.
- Update assets are available where expected.
- Generated packages are not unexpectedly empty.
- Previous release compatibility is maintained.

### 16.6. Packaging Failure Handling

Packaging failures should prevent
publication of an incomplete
production release.

Additional information is available
in:

[Velopack.md](Velopack.md)

---

## 17. GitHub Release Management

### 17.1. Overview

GitHub Releases provides infrastructure
for publishing Twain application
releases and associated distribution
assets.

### 17.2. Release Components

A Twain release may include:

- Release title.
- Application version.
- Git tag.
- Associated source revision.
- Release notes.
- Installation assets.
- Full update packages.
- Delta update packages.
- Update metadata.
- Applicable licensing information.

### 17.3. Draft Releases

Draft releases may provide an
opportunity to review generated
release information before
publication.

Draft release validation should
consider:

- Intended release version.
- Intended source revision.
- Release title.
- Release notes.
- Expected release assets.
- Package version consistency.
- Release channel configuration.
- Previous release compatibility.

### 17.4. Release Publication

Release publication should occur
only after appropriate build,
test, packaging, and release
validation.

Publication makes the release
available according to the
repository and release configuration.

### 17.5. Release Notes

Release notes should communicate
significant changes to users.

Relevant categories may include:

- New functionality.
- Enhancements.
- Bug fixes.
- Performance improvements.
- Compatibility improvements.
- Security improvements.
- Dependency updates.
- Known limitations.
- Breaking changes.

Internal development changes may
be summarized where they materially
affect users or maintainers.

### 17.6. Release Asset Consistency

Release assets should correspond
to the intended release version.

Assets generated from different
source revisions should not be
combined unintentionally.

### 17.7. Release Asset Retention

Previously published release assets
may remain important for:

- Application update discovery.
- Delta update generation.
- Historical distribution.
- Regression investigation.
- Rollback preparation.
- Release reproducibility.

Release assets should not be
deleted indiscriminately.

---

## 18. Application Update Infrastructure

### 18.1. Overview

Twain's release automation must
remain compatible with its
application update infrastructure.

A successful GitHub release does
not independently guarantee that
installed applications can discover
or install the update.

### 18.2. Update Discovery

Update discovery may depend on:

- Repository identity.
- Release availability.
- Release channel.
- Package identifier.
- Application version.
- Update metadata.
- Release asset availability.
- Network accessibility.

### 18.3. Update Compatibility

Release automation should preserve
compatibility with supported
previous application versions.

Particular attention should be
given to changes involving:

- Repository ownership.
- Repository names.
- Package identifiers.
- Release channels.
- Update metadata formats.
- Velopack versions.
- Application installation paths.

### 18.4. Update Validation

Following release publication,
update validation should confirm:

1. An installed previous version
   starts successfully.
2. The application discovers the
   intended new release.
3. The displayed version is correct.
4. Release notes are available
   where expected.
5. Update downloading succeeds.
6. Update installation succeeds.
7. The updated application starts.
8. Existing user configuration
   remains available.
9. Principal application functionality
   remains operational.

### 18.5. Historical Validation

Twain's 3.0.7 release cycle
included successful validation
of the application update process.

The validation included application
startup and representative editing
and configuration functionality
following the update.

This establishes a useful historical
release baseline.

It does not replace validation
of subsequent releases.

---

## 19. Release Cadence

### 19.1. Overview

Twain follows an incremental
development and release strategy.

Regular releases allow improvements
to be distributed without waiting
for completion of an entire
modernization phase.

### 19.2. Regular Releases

Regular development cycles may
include:

- Bug fixes.
- Feature improvements.
- Legacy modernization.
- Automated test expansion.
- Documentation improvements.
- Dependency maintenance.
- Performance improvements.

Release automation should support
repeatable release preparation
without requiring extensive manual
reconfiguration.

### 19.3. Off-cycle Releases

Off-cycle releases may be
appropriate for:

- Critical bug fixes.
- Security corrections.
- Significant application regressions.
- Installation failures.
- Update infrastructure failures.
- Important compatibility corrections.

Off-cycle releases should remain
subject to appropriate validation.

### 19.4. Release Schedule Flexibility

Release automation should not
assume that every release occurs
on a fixed calendar schedule.

The project may adjust release
timing according to development
requirements and application
stability.

### 19.5. Release Readiness

Incomplete development workstreams
do not necessarily prevent a
release.

A release may proceed when the
included functionality remains
appropriately stable and validated.

---

## 20. Workflow Artifacts

### 20.1. Overview

Workflow artifacts allow generated
files to be retained following
workflow execution.

Potential artifacts include:

- Published application files.
- Test result files.
- Build reports.
- Diagnostic reports.
- Installation packages.
- Update packages.
- Release preparation files.

### 20.2. Workflow Artifacts and Release Assets

Workflow artifacts and GitHub
release assets represent different
distribution mechanisms.

| Type | General Purpose |
|------|-----------------|
| Workflow Artifact | Retain files associated with workflow execution. |
| Release Asset | Distribute files associated with a published release. |
| Dependency Cache | Reuse eligible data between workflow executions. |

Workflow artifacts should not
automatically be treated as
production distribution assets.

### 20.3. Artifact Naming

Artifact names should identify
their intended contents.

Relevant naming information may
include:

- Application name.
- Application version.
- Target platform.
- Target architecture.
- Build configuration.
- Artifact category.

### 20.4. Artifact Retention

Artifact retention should balance:

- Regression investigation requirements.
- Release reproducibility.
- Storage consumption.
- Security considerations.
- Repository maintenance requirements.

Temporary workflow artifacts
should not require indefinite
retention without a demonstrated
purpose.

### 20.5. Artifact Integrity

Release preparation should ensure
that artifacts originate from the
intended workflow and source
revision.

Artifacts from untrusted workflow
executions should not be promoted
automatically into production
releases.

---

## 21. Dependency Caching

### 21.1. Overview

Dependency caching may reduce
workflow execution time by
reusing eligible dependency data.

### 21.2. Potential Cache Areas

Potential cache areas include:

- NuGet package data.
- Applicable development tools.
- Other reproducible dependency data.

Generated application output should
not be cached without appropriate
validation of its correctness.

### 21.3. Cache Keys

Cache keys should account for
relevant configuration changes.

Potential inputs include:

- Operating system.
- Target architecture.
- SDK version.
- Dependency configuration.
- Package lock files.
- Applicable tool versions.

### 21.4. Cache Invalidation

Cache invalidation should occur
when relevant dependency or
environment requirements change.

An obsolete cache must not
prevent correct dependency
restoration.

### 21.5. Cache Security

Caches should not contain:

- Repository secrets.
- Authentication credentials.
- Access tokens.
- Private configuration.
- User-specific sensitive information.

Cache contents should not be
assumed trustworthy solely because
they were generated by a previous
workflow.

### 21.6. Cache Performance

Caching should be evaluated using
measured workflow performance.

A cache that introduces complexity
without meaningful improvement
should not be retained solely
because caching is available.

---

## 22. Repository Secrets and Variables

### 22.1. Overview

GitHub Actions supports protected
secrets and non-sensitive
configuration variables.

These mechanisms should be used
according to the sensitivity of
the associated information.

### 22.2. Secrets

Potential secrets may include:

- External service access tokens.
- Package source credentials.
- Code signing credentials.
- Deployment credentials.
- Authorized release service credentials.

Secrets should not be committed
to the repository.

### 22.3. Variables

Non-sensitive configuration may
be maintained using repository
or environment variables.

Potential variables include:

- Application identifiers.
- Distribution channel names.
- Target architecture.
- Non-sensitive build configuration.
- Applicable release configuration.

### 22.4. Secret Availability

Secret availability may depend on:

- Workflow trigger.
- Repository configuration.
- Environment configuration.
- Repository permissions.
- Fork relationship.
- Pull request origin.

Workflows should not assume that
all secrets are available during
every execution.

### 22.5. Secret Logging

Workflow operations must not
intentionally expose sensitive
configuration values.

Secret masking should not be
treated as a substitute for
careful secret handling.

### 22.6. Secret Rotation

Credentials should be rotated
when appropriate, particularly
following:

- Suspected credential exposure.
- Repository ownership changes.
- Changes in authorization requirements.
- Changes in deployment infrastructure.
- Credential expiration.

### 22.7. Repository Transition Review

Repository detachment or ownership
changes should include review of:

- Existing repository secrets.
- Environment secrets.
- Repository variables.
- Workflow permissions.
- External service credentials.
- Release authorization.

The absence of configured repository
secrets does not independently
indicate a configuration problem.

Some workflows may operate using
GitHub-provided authentication.

---

## 23. Workflow Permissions

### 23.1. Overview

GitHub Actions workflows execute
with applicable repository
permissions.

Permissions should follow the
principle of least privilege.

### 23.2. Read-only Operations

Typical build and testing
operations generally require
limited repository access.

An illustrative configuration is:

```yaml
permissions:
  contents: read
```

### 23.3. Release Operations

Release publication may require
additional repository permissions.

An illustrative configuration is:

```yaml
permissions:
  contents: write
```

Write permissions should be
limited to workflows or jobs
that require them.

### 23.4. GitHub Token

GitHub Actions provides an
automatically generated GITHUB_TOKEN
for applicable workflow operations.

Its capabilities depend on the
workflow and repository permission
configuration.

A separate personal access token
should not be introduced unless
the required operation cannot
appropriately use the available
workflow authentication.

### 23.5. Permission Review

Permission configuration should
be reviewed when changes affect:

- Release publication.
- Repository ownership.
- Repository visibility.
- Workflow triggers.
- External integrations.
- Artifact attestations.
- Package distribution.
- Repository maintenance operations.

### 23.6. Protected Environments

GitHub environments may provide
additional release safeguards.

Potential protections include:

- Required approvals.
- Restricted deployment branches.
- Environment-specific secrets.
- Deployment authorization.

These protections should be
evaluated according to Twain's
release requirements.

---

## 24. Workflow Security

### 24.1. Overview

Automated build and release
infrastructure represents an
important software supply chain
security boundary.

A compromised workflow may affect
both the repository and distributed
application packages.

### 24.2. Third-party Actions

Third-party actions should be
reviewed before adoption.

Relevant considerations include:

- Maintainer reputation.
- Source code availability.
- Maintenance activity.
- Required permissions.
- Security history.
- Dependency requirements.
- Licensing.
- Execution behavior.

### 24.3. Action Version Pinning

Actions may be referenced using:

- Branch names.
- Version tags.
- Full commit SHA values.

Pinning to a reviewed full commit
SHA provides stronger protection
against unexpected changes to
mutable action references.

Action updates should be reviewed
and maintained appropriately.

### 24.4. Untrusted Repository Input

Repository content and workflow
event data may contain untrusted
input.

Examples include:

- Pull request titles.
- Pull request descriptions.
- Issue titles.
- Branch names.
- Commit messages.
- User-supplied workflow inputs.

Untrusted values should not be
inserted directly into executable
shell commands.

### 24.5. Pull Request Security

Workflows associated with external
contributions should avoid granting
untrusted code access to privileged
repository operations.

Particular care is required when
using pull_request_target or
privileged workflow chains.

Untrusted pull request code should
not be executed with production
release credentials.

### 24.6. Release Isolation

Production release operations
should remain appropriately isolated
from untrusted validation operations.

Release workflows should verify
the source revision and artifact
origin before publication.

### 24.7. Dependency Security

Workflow security review should
include:

- NuGet dependencies.
- GitHub Actions dependencies.
- Development tools.
- Packaging tools.
- Native dependencies.
- Embedded web resources.
- Downloaded executable tools.

### 24.8. Downloaded Tools

Tools downloaded during workflow
execution should originate from
approved sources.

Where practical, downloaded tools
should be validated using applicable:

- Version information.
- Cryptographic checksums.
- Digital signatures.
- Package integrity mechanisms.

### 24.9. Code Signing

Application code signing may
provide additional distribution
integrity and publisher verification.

Potential future signing requirements
include:

- Certificate management.
- Protected signing credentials.
- Trusted timestamping.
- Controlled signing workflows.
- Signature verification.
- Certificate expiration management.

Code signing implementation and
requirements should be documented
separately when applicable.

### 24.10. Artifact Attestations

Build provenance and artifact
attestations may provide additional
information about how distributed
application files were generated.

Future evaluation may consider:

- Source revision verification.
- Workflow identity.
- Build environment information.
- Artifact integrity.
- Software supply chain requirements.

---

## 25. Workflow Concurrency

### 25.1. Overview

Multiple workflow executions may
occur concurrently.

Concurrency management can help
prevent unnecessary resource usage
and conflicting release operations.

### 25.2. Continuous Integration

Superseded continuous integration
runs may be eligible for
cancellation.

This may reduce unnecessary
execution when newer commits
replace earlier validation requests.

### 25.3. Release Operations

Release workflows require
particular attention to concurrency.

Concurrent release operations may
introduce conflicts involving:

- Release tags.
- Application versions.
- Release assets.
- Update metadata.
- Previous release packages.
- Distribution channels.

Production release workflows should
not be canceled or superseded
indiscriminately.

### 25.4. Illustrative Configuration

An illustrative continuous
integration configuration is:

```yaml
concurrency:
  group: ci-${{ github.ref }}
  cancel-in-progress: true
```

The appropriate concurrency
configuration depends on the
workflow's responsibilities.

Release workflows may require
different cancellation behavior.

---

## 26. Workflow Performance

### 26.1. Overview

Workflow performance affects
development feedback and release
preparation duration.

Potential performance considerations
include:

- Runner initialization.
- Source checkout.
- Dependency restoration.
- Compilation.
- Automated testing.
- Application publishing.
- Package generation.
- Artifact uploading.
- Release asset downloading.

### 26.2. Performance Measurements

| Measurement | Purpose |
|-------------|---------|
| Queue Duration | Measures time awaiting runner availability. |
| Checkout Duration | Measures source retrieval time. |
| Restore Duration | Measures dependency restoration time. |
| Build Duration | Measures compilation time. |
| Test Duration | Measures regression testing time. |
| Publish Duration | Measures application publishing time. |
| Package Duration | Measures package generation time. |
| Upload Duration | Measures artifact transfer time. |
| Total Workflow Duration | Measures complete workflow execution time. |

### 26.3. Performance Optimization

Potential improvements include:

- Appropriate dependency caching.
- Avoiding redundant restoration.
- Avoiding redundant compilation.
- Independent job execution.
- Appropriate test parallelization.
- Reduced unnecessary artifact transfers.
- Appropriate workflow trigger filtering.
- Cancellation of superseded validation runs.

### 26.4. Optimization Safety

Workflow optimization should not
reduce validation quality or
release correctness.

Examples of inappropriate
optimization include:

- Skipping required regression tests.
- Publishing unverified cached output.
- Removing necessary dependency checks.
- Reusing obsolete release metadata.
- Disabling security validation.

### 26.5. Application Performance Distinction

GitHub Actions execution performance
and Twain application runtime
performance represent separate
investigation areas.

A faster workflow does not
necessarily indicate a faster
desktop application.

---

## 27. Workflow Diagnostics

### 27.1. Overview

Workflow logs provide information
about automated build and release
operations.

Useful diagnostics should identify
the stage and cause of a failure.

### 27.2. Diagnostic Categories

Potential diagnostic categories
include:

- Runner initialization.
- Source checkout.
- SDK configuration.
- Dependency restoration.
- Compilation.
- Automated testing.
- Version generation.
- Application publishing.
- Package generation.
- Artifact uploading.
- Release publication.
- Authentication.
- Repository permissions.

### 27.3. Diagnostic Information

| Information | Purpose |
|-------------|---------|
| Workflow Name | Identifies the automated process. |
| Workflow Run ID | Identifies the individual execution. |
| Job Name | Identifies the affected workflow job. |
| Step Name | Identifies the affected operation. |
| Source Commit | Identifies the source revision. |
| Branch | Identifies the applicable development branch. |
| Runner Image | Identifies the execution environment. |
| SDK Version | Identifies the applicable .NET SDK. |
| Application Version | Identifies the generated version. |
| Exit Code | Identifies the operation result. |
| Duration | Identifies execution time. |
| Error Information | Supports failure investigation. |

### 27.4. Diagnostic Output

Workflow output should provide
useful technical information
without exposing sensitive data.

Excessive logging may make
important failures more difficult
to identify.

### 27.5. Workflow Annotations

GitHub Actions supports workflow
annotations and job summaries.

These capabilities may improve
visibility of:

- Compiler diagnostics.
- Test failures.
- Version information.
- Packaging results.
- Release preparation results.
- Security findings.

### 27.6. Job Summaries

Potential workflow summaries
may include:

- Application version.
- Source commit.
- Target platform.
- Build result.
- Test result.
- Published application size.
- Generated package names.
- Release asset sizes.
- Total execution duration.

These summaries represent potential
future improvements rather than
verified current workflow output.

---

## 28. Failure Investigation

### 28.1. Overview

Workflow failures should be
investigated systematically.

The first visible error may not
always identify the underlying
cause.

### 28.2. Investigation Procedure

1. Identify the failed workflow.
2. Identify the failed job.
3. Identify the first relevant
   failed step.
4. Review the associated error.
5. Identify the source commit.
6. Review recent relevant changes.
7. Compare the failed execution
   with a successful execution.
8. Determine whether the problem
   is reproducible locally.
9. Determine whether the problem
   is environment-specific.
10. Implement the smallest
    appropriate correction.
11. Repeat applicable local
    validation.
12. Re-execute the workflow.
13. Confirm the correction.
14. Document significant findings.

### 28.3. Secondary Failures

A failed compilation or restoration
operation may cause subsequent
failures.

Examples include:

- Missing compiled assemblies.
- Missing test assemblies.
- Missing published files.
- Missing package inputs.
- Missing release assets.

Investigation should prioritize
the underlying failure rather
than independently correcting
every resulting error.

### 28.4. Transient Failures

Potential transient failures include:

- Temporary network failures.
- Package source interruptions.
- Runner availability problems.
- GitHub service interruptions.
- Temporary artifact transfer failures.

Re-executing a workflow may be
appropriate when evidence indicates
a transient infrastructure problem.

Repeated execution should not
replace investigation of a
persistent application or
configuration failure.

### 28.5. Local and Automated Differences

A successful local build does
not independently establish a
successful automated build.

Potential differences include:

- SDK versions.
- Operating system versions.
- Installed dependencies.
- Environment variables.
- Repository checkout history.
- File path behavior.
- Build configuration.
- Native runtime availability.
- Cached dependency data.

---

## 29. Release Failure and Recovery

### 29.1. Overview

Release automation should account
for failures occurring during
release preparation or publication.

### 29.2. Pre-publication Failures

Failures before release publication
should generally leave the existing
production release unchanged.

Examples include:

- Compilation failures.
- Regression test failures.
- Publishing failures.
- Packaging failures.
- Artifact upload failures.

### 29.3. Partial Release Publication

A partially published release
may contain incomplete or
inconsistent assets.

Recovery should account for:

- Release visibility.
- Application update discovery.
- Existing downloaded packages.
- Release metadata consistency.
- Version ordering.
- Previous release availability.

### 29.4. Incorrect Release Version

An incorrectly generated release
version may affect:

- Application version display.
- Update discovery.
- Package ordering.
- Delta update compatibility.
- Release identification.

Version corrections should account
for already distributed packages.

### 29.5. Rollback Considerations

Application release rollback may
involve:

- Reverting source changes.
- Correcting workflow configuration.
- Preparing a corrective release.
- Managing incorrect release assets.
- Restoring appropriate release metadata.
- Communicating known problems.

Publishing a lower application
version may not automatically
cause installed applications to
downgrade.

Corrective release strategies should
remain compatible with Velopack's
versioning and update behavior.

### 29.6. Published Release Modification

Previously published release
assets should not be replaced
or removed without considering
application update compatibility
and distribution integrity.

Where appropriate, a corrective
release with a new version should
be preferred over silently replacing
previously distributed application
packages.

---

## 30. Cross-platform Automation

### 30.1. Overview

Twain's Avalonia architecture
provides a foundation for future
cross-platform desktop support.

GitHub Actions can support
multiple operating system and
architecture configurations.

### 30.2. Potential Build Matrix

| Platform | Architecture | Status |
|----------|--------------|--------|
| Windows | x64 | Current distribution target. |
| Windows | ARM64 | Potential future target. |
| Linux | x64 | Potential future target. |
| Linux | ARM64 | Potential future target. |
| macOS | x64 | Potential future target. |
| macOS | ARM64 | Potential future target. |

Future targets require independent
technical and distribution
validation.

### 30.3. Platform-independent Testing

Platform-independent Twain
components may eventually be
validated on multiple operating
systems.

Potential candidates include:

- Wikitext parsing.
- General Fixes.
- Reference processing.
- Article Alerts.
- Wikilink analysis.
- MediaWiki API models.
- List provider logic.
- Custom module compilation.
- Configuration serialization.

Actual eligibility depends on
project target frameworks and
dependency requirements.

### 30.4. Platform-specific Testing

Platform-specific functionality
may require dedicated validation.

Examples include:

- Windows Credential Manager.
- WebView2 hosting.
- Native clipboard integration.
- Operating system notifications.
- Native file dialogs.
- Application installation.
- Application updating.
- Native browser hosting.

### 30.5. Platform-specific Distribution

Each supported platform may
require different:

- Publishing configuration.
- Runtime identifiers.
- Native dependencies.
- Package formats.
- Installation procedures.
- Code signing requirements.
- Distribution assets.
- Update infrastructure.

### 30.6. Cross-platform Release Automation

Future release automation may
generate platform-specific
application packages from a
common source revision.

Release metadata should clearly
identify the applicable platform
and architecture.

### 30.7. Development Scope

Cross-platform target framework
migration remains a separate
Twain development workstream.

Additional runner configurations
should be introduced incrementally
as the applicable application
components become compatible.

---

## 31. Illustrative Continuous Integration Workflow

The following example demonstrates
a basic .NET continuous integration
workflow.

It is architectural guidance and
does not replace Twain's existing
workflow configuration.

```yaml
name: Continuous Integration

on:
  push:
  pull_request:
  workflow_dispatch:

permissions:
  contents: read

concurrency:
  group: ci-${{ github.ref }}
  cancel-in-progress: true

jobs:
  build-and-test:
    name: Build and Test
    runs-on: windows-latest

    steps:
      - name: Checkout Source
        uses: actions/checkout@v4
        with:
          fetch-depth: 0

      - name: Configure .NET SDK
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - name: Display Environment Information
        run: dotnet --info

      - name: Restore Dependencies
        run: dotnet restore

      - name: Build Solution
        run: dotnet build --configuration Release --no-restore

      - name: Execute Tests
        run: dotnet test --configuration Release --no-build --no-restore --logger trx
```

Action versions, runner images,
SDK selection, solution paths,
trigger configuration, and security
settings should be reviewed before
adopting this example.

Production workflows should follow
the applicable action pinning and
permission requirements.

---

## 32. Workflow Modification Procedure

### 32.1. Pre-modification Review

Before modifying a workflow:

1. Identify the workflow's purpose.
2. Review its current configuration.
3. Review its trigger conditions.
4. Review applicable permissions.
5. Review its dependency requirements.
6. Review recent successful executions.
7. Review existing failure information.
8. Identify affected release operations.
9. Establish the intended modification.
10. Identify required validation.

### 32.2. Modification

Workflow changes should be
implemented incrementally.

Unrelated changes should remain
separate where practical.

Examples of independently
reviewable changes include:

- SDK version updates.
- Action version updates.
- Runner image updates.
- Permission changes.
- Cache configuration changes.
- Test reporting changes.
- Packaging configuration changes.
- Release trigger changes.

### 32.3. Validation

Following modification:

1. Review YAML syntax.
2. Review workflow expressions.
3. Review applicable shell commands.
4. Confirm required permissions.
5. Execute applicable local validation.
6. Commit the workflow modification.
7. Execute the affected workflow.
8. Review all relevant job results.
9. Verify generated artifacts.
10. Verify release behavior where applicable.

### 32.4. Completion

After successful validation:

- Record significant changes.
- Update relevant documentation.
- Preserve useful diagnostic information.
- Confirm unrelated workflows remain functional.
- Retain the ability to revert the change.

---

## 33. Action and Tool Upgrade Procedure

### 33.1. Overview

GitHub Actions and associated
development tools require periodic
maintenance.

### 33.2. Pre-upgrade Review

Review:

- Current action or tool version.
- Proposed version.
- Upstream release notes.
- Breaking changes.
- Security advisories.
- Runtime requirements.
- Runner compatibility.
- Permission requirements.
- Licensing changes.

### 33.3. Upgrade Validation

Validate:

- Source checkout.
- SDK configuration.
- Dependency restoration.
- Application compilation.
- Regression testing.
- Version generation.
- Application publishing.
- Package generation.
- Artifact handling.
- Release publication.

Validation scope should reflect
the responsibilities of the
updated action or tool.

### 33.4. Upgrade Isolation

Action and tool upgrades should
generally remain separate from
unrelated application changes.

This simplifies identification
of workflow regressions.

### 33.5. Deprecation Management

Deprecated actions, runner images,
and workflow commands should
be reviewed and replaced where
appropriate.

Deprecation warnings should not
be ignored indefinitely.

---

## 34. Validation Checklists

### 34.1. Continuous Integration

- [ ] Intended workflow executes.
- [ ] Intended source revision is retrieved.
- [ ] Required repository history is available.
- [ ] Appropriate .NET SDK is configured.
- [ ] Dependencies restore successfully.
- [ ] Solution compiles successfully.
- [ ] Automated tests execute successfully.
- [ ] Test failures are reported appropriately.
- [ ] Compiler diagnostics are available.
- [ ] Workflow permissions are appropriate.

### 34.2. Release Preparation

- [ ] Intended release branch is identified.
- [ ] Intended application version is configured.
- [ ] Intended changes are committed.
- [ ] Applicable local validation succeeds.
- [ ] Main branch integration succeeds.
- [ ] Intended release commit is confirmed.
- [ ] Required workflows complete successfully.
- [ ] Generated version information is correct.
- [ ] Application publishing succeeds.
- [ ] Required application resources are present.
- [ ] Velopack packaging succeeds.

### 34.3. Release Publication

- [ ] Release title is correct.
- [ ] Release version is correct.
- [ ] Release tag identifies the intended revision.
- [ ] Release notes are accurate.
- [ ] Expected installation assets are available.
- [ ] Expected update packages are available.
- [ ] Release metadata is consistent.
- [ ] Release channel is correct.
- [ ] Release assets originate from the intended build.
- [ ] Release publication succeeds.

### 34.4. Installed Application Validation

- [ ] Installer executes successfully.
- [ ] Application starts successfully.
- [ ] About window displays the expected version.
- [ ] Profile functionality operates correctly.
- [ ] Application preferences remain available.
- [ ] Article loading operates correctly.
- [ ] Editor functionality operates correctly.
- [ ] Article difference presentation operates correctly.
- [ ] Find and Replace operates correctly.
- [ ] General Fixes operate correctly.
- [ ] Article Alerts operate correctly.
- [ ] Custom modules operate correctly.
- [ ] Skip and Stop operate correctly.

### 34.5. Application Update Validation

- [ ] Previous application version starts.
- [ ] New release is discovered.
- [ ] Available version is correct.
- [ ] Release notes are available where expected.
- [ ] Update downloads successfully.
- [ ] Update installs successfully.
- [ ] Updated application starts.
- [ ] Existing profiles remain available.
- [ ] Existing preferences remain available.
- [ ] Representative editing functionality succeeds.

### 34.6. Security Validation

- [ ] Workflow permissions follow least privilege.
- [ ] Sensitive values are not committed.
- [ ] Sensitive values are not exposed in logs.
- [ ] Third-party actions are appropriately reviewed.
- [ ] Action references are appropriately controlled.
- [ ] Untrusted code cannot access release credentials.
- [ ] Release operations use approved source revisions.
- [ ] Release artifact origins are verified.
- [ ] Downloaded tools originate from approved sources.

### 34.7. Repository Transition Validation

- [ ] Repository history remains available.
- [ ] Required branches remain available.
- [ ] Required tags remain available.
- [ ] Workflow definitions remain available.
- [ ] Workflow permissions are reviewed.
- [ ] Repository secrets are reviewed.
- [ ] Repository variables are reviewed.
- [ ] Existing release assets remain available.
- [ ] Build workflows execute successfully.
- [ ] Release workflows execute successfully.
- [ ] Application update discovery remains functional.

---

## 35. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Workflow does not execute. | Incorrect trigger or branch filtering. | Review workflow trigger configuration. |
| Workflow remains queued. | Runner availability or concurrency restrictions. | Review runner and concurrency information. |
| Source checkout fails. | Repository access or checkout configuration problem. | Review repository permissions and checkout settings. |
| Version generation fails. | Insufficient Git history or invalid version configuration. | Review checkout depth and version configuration. |
| Incorrect application version is generated. | Incorrect source revision or version configuration. | Review commit identity and version generation output. |
| SDK initialization fails. | Unavailable or incompatible SDK version. | Review SDK configuration and runner environment. |
| Dependency restoration fails. | Package source or dependency configuration problem. | Review NuGet restoration output. |
| Local build succeeds but workflow fails. | Environment or configuration difference. | Compare SDK, dependencies, build configuration, and repository state. |
| Compilation fails. | Source code or dependency regression. | Review the first relevant compiler error. |
| Test assemblies are missing. | Earlier compilation failure or configuration mismatch. | Review preceding build results. |
| Automated tests fail. | Application regression or environment-specific behavior. | Review test failure information. |
| Application publishing fails. | Publishing configuration or dependency problem. | Review publish command and project configuration. |
| Published application does not start. | Missing resources or native dependencies. | Compare published output with application requirements. |
| Velopack packaging fails. | Invalid package inputs or version configuration. | Review packaging arguments and published files. |
| Delta packages are unavailable. | Previous release packages are unavailable or incompatible. | Review previous release assets and package metadata. |
| Release asset upload fails. | Permission, network, or release configuration problem. | Review workflow permissions and upload output. |
| Release publication is denied. | Insufficient repository permissions. | Review GITHUB_TOKEN permissions and repository configuration. |
| Release contains incorrect files. | Incorrect artifact selection or source revision. | Review artifact origin and packaging inputs. |
| Application cannot discover an update. | Incorrect release metadata, repository identity, or channel. | Review Velopack metadata and published release configuration. |
| Update downloads but does not install. | Package integrity or installation compatibility problem. | Review generated packages and application update diagnostics. |
| Workflow fails following repository detachment. | Repository configuration or permission differences. | Review repository settings and workflow authorization. |
| Workflow execution is unusually slow. | Dependency restoration, runner, build, or packaging overhead. | Compare individual workflow step durations. |
| Workflow reports deprecated actions. | Obsolete action or runtime configuration. | Review upstream maintenance requirements. |
| Workflow is canceled unexpectedly. | Concurrency configuration or manual cancellation. | Review workflow execution and concurrency settings. |

Troubleshooting should distinguish
application defects from workflow,
runner, dependency, packaging,
repository, and external service
problems.

---

## 36. Known Limitations and Considerations

Current automation considerations
include:

- GitHub Actions depends on external
  service availability.
- Hosted runner environments may
  change over time.
- Workflow execution depends on
  appropriate repository permissions.
- Git-based versioning requires
  appropriate repository history.
- Dependency restoration may depend
  on external package sources.
- Automated builds do not replace
  installed application validation.
- Automated tests do not replace
  desktop user interface validation.
- Successful packaging does not
  independently establish successful
  application updating.
- Release assets and workflow
  artifacts have different retention
  and distribution characteristics.
- Cross-platform workflow support
  depends on application compatibility.
- Workflow security requires ongoing
  maintenance.
- Third-party actions may introduce
  additional supply chain risks.
- Application code signing and
  provenance requirements require
  separate evaluation where applicable.

These considerations should be
reviewed as Twain's automation
infrastructure continues to evolve.

---

## 37. Future Improvements

The following improvements may be
considered during future development
cycles.

| ID | Improvement |
|----|-------------|
| GHA-01 | Establish an authoritative inventory of current workflows. |
| GHA-02 | Document current workflow trigger configurations. |
| GHA-03 | Document current workflow permissions. |
| GHA-04 | Review repository branch protection requirements. |
| GHA-05 | Review workflow runner image selection. |
| GHA-06 | Establish consistent .NET SDK configuration. |
| GHA-07 | Review dependency restoration configuration. |
| GHA-08 | Evaluate dependency caching effectiveness. |
| GHA-09 | Eliminate unnecessary duplicate build operations. |
| GHA-10 | Improve automated test result reporting. |
| GHA-11 | Retain applicable test result artifacts. |
| GHA-12 | Evaluate automated test coverage reporting. |
| GHA-13 | Improve workflow failure annotations. |
| GHA-14 | Establish build and release job summaries. |
| GHA-15 | Improve generated version verification. |
| GHA-16 | Improve release commit verification. |
| GHA-17 | Improve published application validation. |
| GHA-18 | Establish published application size reporting. |
| GHA-19 | Establish release package size reporting. |
| GHA-20 | Improve release asset completeness validation. |
| GHA-21 | Improve previous release compatibility validation. |
| GHA-22 | Review release workflow concurrency. |
| GHA-23 | Review cancellation of superseded CI executions. |
| GHA-24 | Evaluate documentation-only workflow filtering. |
| GHA-25 | Review workflow artifact retention requirements. |
| GHA-26 | Review action version pinning. |
| GHA-27 | Establish periodic action dependency maintenance. |
| GHA-28 | Review third-party action security requirements. |
| GHA-29 | Review untrusted contribution workflow isolation. |
| GHA-30 | Evaluate automated dependency vulnerability reporting. |
| GHA-31 | Evaluate automated code security analysis. |
| GHA-32 | Evaluate application code signing requirements. |
| GHA-33 | Evaluate build provenance and artifact attestations. |
| GHA-34 | Evaluate software bill of materials generation. |
| GHA-35 | Establish workflow performance measurements. |
| GHA-36 | Evaluate reusable workflow opportunities. |
| GHA-37 | Evaluate automated release note assistance. |
| GHA-38 | Improve release failure recovery procedures. |
| GHA-39 | Establish release metadata integrity checks. |
| GHA-40 | Evaluate automated installation smoke tests. |
| GHA-41 | Evaluate automated application update smoke tests. |
| GHA-42 | Evaluate platform-independent Linux test execution. |
| GHA-43 | Evaluate platform-independent macOS test execution. |
| GHA-44 | Establish future cross-platform build matrices. |
| GHA-45 | Establish future platform-specific release packaging. |
| GHA-46 | Improve workflow troubleshooting documentation. |

These identifiers are local
documentation references.

They do not replace Twain's
formal development task register.

Implementation remains subject
to development priorities,
security requirements, technical
review, and application compatibility.

The following related areas remain
separate development workstreams:

- Cross-platform target framework migration.
- Application performance investigation.
- Published application size optimization.
- Application diagnostic infrastructure.
- Application update modernization.
- Dependency modernization.
- Legacy compatibility modernization.
- Automated regression test expansion.
- Application security improvements.

---

## 38. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Solution Inventory.
- Dependency Audit.
- Code Health Assessment.
- Change Control Log.
- Migration Assessment.
- Developer and Contributor Guide.
- Build, Packaging, and Release Procedures.
- Installation and Updating Guide.
- Troubleshooting and Diagnostics Guide.
- Documentation Standards and Templates.

Related development documentation:

- [.NET](DotNet.md)
- [NUnit](NUnit.md)
- [Nerdbank.GitVersioning](Nerdbank.GitVersioning.md)
- [Velopack](Velopack.md)
- [Avalonia](Avalonia.md)
- [WebView2](WebView2.md)
- [Roslyn](Roslyn.md)
- [Monaco Editor](Monaco.md)

External documentation:

- [GitHub Actions](https://docs.github.com/actions)
- [Workflow Syntax](https://docs.github.com/actions/writing-workflows/workflow-syntax-for-github-actions)
- [GitHub Actions Security](https://docs.github.com/actions/security-for-github-actions)
- [GitHub Releases](https://docs.github.com/repositories/releasing-projects-on-github)
- [GitHub Actions Marketplace](https://github.com/marketplace?type=actions)
- [GitHub Checkout Action](https://github.com/actions/checkout)
- [GitHub Setup .NET Action](https://github.com/actions/setup-dotnet)
- [GitHub Upload Artifact Action](https://github.com/actions/upload-artifact)
- [GitHub Download Artifact Action](https://github.com/actions/download-artifact)
- [GitHub Cache Action](https://github.com/actions/cache)
- [.NET Documentation](https://learn.microsoft.com/dotnet/)
- [.NET CLI Documentation](https://learn.microsoft.com/dotnet/core/tools/)
- [NUnit Documentation](https://docs.nunit.org/)
- [Nerdbank.GitVersioning](https://github.com/dotnet/Nerdbank.GitVersioning)
- [Velopack Documentation](https://docs.velopack.io/)

---

## 39. Document Maintenance

This document should be reviewed
whenever changes materially affect
Twain's automated development,
build, testing, publishing,
packaging, or release infrastructure.

Relevant changes include:

- Repository ownership changes.
- Repository configuration changes.
- Workflow additions.
- Workflow removals.
- Workflow trigger changes.
- Branching practice changes.
- Runner configuration changes.
- .NET SDK upgrades.
- Dependency configuration changes.
- Action version upgrades.
- Automated testing changes.
- Version generation changes.
- Publishing configuration changes.
- Velopack upgrades.
- Packaging configuration changes.
- Release distribution changes.
- Application update changes.
- Workflow permission changes.
- Secret management changes.
- Security requirements.
- Artifact retention changes.
- Cross-platform support changes.
- Release procedure changes.

Documentation should distinguish
implemented workflow functionality
from proposed improvements.

The repository workflow definitions
remain authoritative for the exact
implemented automation configuration.

Historical information should be
retained where it provides useful
migration, troubleshooting, release,
or compatibility context.

### 39.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial GitHub Actions development documentation covering continuous integration, automated testing, version generation, publishing, packaging, release distribution, workflow security, repository independence, and future cross-platform automation. |
