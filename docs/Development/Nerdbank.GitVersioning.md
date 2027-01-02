
# Nerdbank.GitVersioning

## 1. Overview

Twain uses Nerdbank.GitVersioning to generate application
version information based on source control history and
project version configuration.

Nerdbank.GitVersioning provides a consistent approach
to identifying application builds and associating
distributed application versions with their corresponding
source code revisions.

Within Twain, Nerdbank.GitVersioning supports:

- Automated application version generation.
- Assembly version information.
- File version information.
- Informational version information.
- Git commit identification.
- Development build identification.
- Release version consistency.
- Continuous integration.
- Application packaging.
- Release reproducibility.
- Diagnostic version reporting.

Nerdbank.GitVersioning forms an important part of
Twain's incremental development and release
infrastructure.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | Nerdbank.GitVersioning |
| Abbreviation | NBGV |
| Maintainer | Nerdbank.GitVersioning contributor community |
| Repository | https://github.com/dotnet/Nerdbank.GitVersioning |
| Documentation | https://dotnet.github.io/Nerdbank.GitVersioning/ |
| Distribution | NuGet and .NET command-line tools |
| License | MIT |
| Twain Target Framework | .NET 10 |
| Source Control | Git |
| Distribution Integration | Velopack |
| Continuous Integration | GitHub Actions |

### 2.1. Principal Components

| Component | Purpose |
|-----------|---------|
| Nerdbank.GitVersioning | MSBuild-integrated version generation. |
| nbgv | Command-line tooling for version inspection and management. |
| version.json | Configuration defining version generation behavior. |
| Git History | Source control information used to calculate version information. |
| Generated Version Properties | Version information made available during application compilation. |
| Cloud Build Integration | Version information exposed to compatible automated build environments. |

The authoritative installed package and tooling versions
are maintained in the applicable project files, tool
manifests, and automated workflow configuration.

### 2.2. Dependency Classification

Nerdbank.GitVersioning primarily represents a build-time
development dependency.

Its principal responsibility is generating version
information during the build process.

Version generation infrastructure should not introduce
unnecessary runtime dependencies into the distributed
Twain application.

### 2.3. Version Compatibility

Nerdbank.GitVersioning upgrades should consider:

- .NET SDK compatibility.
- MSBuild compatibility.
- Git repository compatibility.
- Version configuration compatibility.
- Generated version property behavior.
- Command-line tool compatibility.
- GitHub Actions integration.
- Velopack packaging compatibility.

---

## 3. Licensing

Nerdbank.GitVersioning is distributed under the MIT License.

The upstream repository and licensing information are
available at:

https://github.com/dotnet/Nerdbank.GitVersioning

Dependency reviews should consider:

- NuGet package licensing.
- Command-line tool licensing.
- Associated build dependencies.
- Transitive dependency licensing.
- Applicable copyright and attribution requirements.

The use of Nerdbank.GitVersioning does not change
Twain's existing licensing and attribution obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Versioning

The original AutoWikiBrowser application maintained
application version information through its historical
.NET application and release infrastructure.

Historical version information remains useful for:

- Identifying original AutoWikiBrowser releases.
- Establishing modernization baselines.
- Investigating historical defects.
- Reviewing compatibility requirements.
- Understanding project development history.

Historical AutoWikiBrowser version identifiers should
not be rewritten solely to reflect Twain's current
application identity.

### 4.2. Modernization of Version Generation

During the modernization of AutoWikiBrowser into
Twain, application version generation was migrated
to Nerdbank.GitVersioning.

The objectives of this migration include:

- Reducing manual version maintenance.
- Improving version consistency.
- Integrating version generation with Git.
- Identifying individual application builds.
- Supporting automated release workflows.
- Improving diagnostic version information.
- Supporting frequent incremental releases.
- Improving release reproducibility.

### 4.3. Independent Project Identity

Twain subsequently transitioned from an
AutoWikiBrowser repository fork to an independently
maintained GitHub repository.

The transition required consideration of:

- Git commit history.
- Existing version configuration.
- Historical release tags.
- Published application versions.
- Automated build workflows.
- Velopack package compatibility.
- Application update continuity.

Repository independence does not inherently require
resetting application version numbers or rewriting
historical Git commits.

### 4.4. Incremental Release Strategy

Twain uses incremental development cycles rather
than requiring all modernization workstreams to
be completed before distributing improvements.

Automated version generation supports this strategy
by providing consistent identification of application
builds and releases.

---

## 5. Versioning Terminology

### 5.1. General Terminology

| Term | Description |
|------|-------------|
| Base Version | Version established by the applicable version configuration. |
| Version Height | Git history-derived value calculated according to NBGV versioning rules. |
| Commit Hash | Identifier associated with a Git commit. |
| Short Commit Hash | Abbreviated representation of a Git commit identifier. |
| Assembly Version | Version associated with a compiled .NET assembly identity. |
| File Version | Version associated with a compiled executable or library file. |
| Informational Version | Descriptive version information that may include Git metadata. |
| Package Version | Version assigned to a distributable package. |
| Public Release | Build identified as a public release under the applicable configuration. |
| Prerelease Version | Version containing an applicable prerelease identifier. |
| Build Metadata | Additional version information that does not necessarily affect version precedence. |
| Release Tag | Git tag identifying a particular release revision. |
| Source Revision | Specific source control state used to produce a build. |

### 5.2. Application Version

The application version is the version presented
to users through applicable Twain interfaces.

Application version information may appear in:

- The About window.
- Update notifications.
- Release notes.
- Diagnostic reports.
- Error reports.
- Application properties.
- Installer information.

The displayed application version should be
understandable to users while retaining sufficient
technical information for troubleshooting.

### 5.3. Technical Version Information

Technical version information may include:

- Base version.
- Generated version height.
- Full assembly version.
- File version.
- Informational version.
- Git commit identifier.
- Prerelease identifier.
- Public release status.

Technical version information may be more detailed
than the primary version displayed to users.

---

## 6. Twain Versioning Architecture

### 6.1. Component Responsibilities

| Component | Responsibility |
|-----------|----------------|
| Git | Maintains source control history and commit identifiers. |
| version.json | Defines applicable version generation configuration. |
| Nerdbank.GitVersioning | Calculates and generates build version information. |
| MSBuild | Integrates generated version information into compiled projects. |
| Twain.Desktop | Provides application hosting and applicable executable version information. |
| Twain.UI | Presents application version information to users. |
| Twain.Diagnostics | Uses applicable version information for diagnostic reporting. |
| GitHub Actions | Uses generated version information during automated build and release operations. |
| Velopack | Uses the applicable package version for distribution and update operations. |
| GitHub Releases | Associates published distribution assets with release information and Git tags. |

This table describes architectural responsibilities
rather than an exhaustive inventory of current
implementation locations.

### 6.2. Version Generation Workflow

The general version generation workflow is:

```mermaid
flowchart TD
    A[Git Repository History]
    B[Version Configuration]
    C[Current Source Revision]
    D[Nerdbank.GitVersioning]
    E[Generated Version Properties]
    F[MSBuild Compilation]
    G[Application Assemblies]
    H[Application Version Display]
    I[Diagnostic Version Information]
    J[Velopack Packaging]
    K[GitHub Release]

    A --> D
    B --> D
    C --> D
    D --> E
    E --> F
    F --> G
    G --> H
    G --> I
    E --> J
    G --> J
    J --> K
```

This diagram represents the conceptual versioning
architecture rather than the exact current
implementation of the Twain build workflows.

### 6.3. Separation of Responsibilities

Version generation should remain distinguishable from:

- Application functionality.
- Application update policy.
- Application packaging.
- Release publication.
- Release notes generation.
- Git branch management.
- Git tag management.
- User interface presentation.

Nerdbank.GitVersioning generates version information.

It does not independently determine whether an
application build is ready for public distribution.

---

## 7. Version Configuration

### 7.1. Overview

Nerdbank.GitVersioning uses version.json configuration
files to establish version generation behavior.

The applicable configuration is evaluated in
conjunction with Git repository information.

### 7.2. Configuration Location

Version configuration should be maintained in a
predictable location within the source repository.

A repository-level configuration may establish
a shared version baseline for multiple projects.

Additional configuration files may be used when
individual projects require different versioning
behavior.

Unnecessary duplication of version configuration
should be avoided.

### 7.3. Illustrative Configuration

A simplified configuration may resemble:

```json
{
  "$schema": "https://dotnet.github.io/Nerdbank.GitVersioning/version.schema.json",
  "version": "3.0.8",
  "publicReleaseRefSpec": [
    "^refs/heads/main$",
    "^refs/tags/v\\d+\\.\\d+\\.\\d+$"
  ]
}
```

This configuration is illustrative.

It does not represent a verified copy of the
current Twain version.json file.

The actual configuration must be obtained from
the Twain source repository.

### 7.4. Configuration Properties

Common Nerdbank.GitVersioning configuration
properties include:

| Property | Purpose |
|----------|---------|
| version | Establishes the applicable base version. |
| assemblyVersion | Configures generated assembly version behavior. |
| versionHeightOffset | Adjusts the calculated version height where required. |
| publicReleaseRefSpec | Identifies Git references eligible for public release version behavior. |
| gitCommitIdShortFixedLength | Configures a fixed abbreviated commit identifier length. |
| gitCommitIdShortAutoMinimum | Configures the minimum automatically determined abbreviated commit identifier length. |
| nugetPackageVersion | Configures applicable NuGet package version behavior. |
| cloudBuild | Configures integration with supported cloud build environments. |
| pathFilters | Controls which repository paths contribute to applicable version height calculations. |
| inherit | Allows configuration inheritance from an applicable parent configuration. |

Property availability and behavior depend on
the installed Nerdbank.GitVersioning version.

The upstream configuration schema and documentation
should be consulted before introducing new properties.

### 7.5. Configuration Management

Version configuration changes should be:

- Intentional.
- Reviewed.
- Committed to source control.
- Consistent with the intended release version.
- Compatible with existing application installations.
- Validated against the release packaging process.

Version configuration should not be modified solely
to conceal an unexpected version generation result.

Unexpected version information should be investigated
before corrective configuration changes are introduced.

---

## 8. Semantic Versioning

### 8.1. Overview

Semantic Versioning provides a conventional approach
to communicating application version information.

The conventional format is:

    MAJOR.MINOR.PATCH

Additional prerelease identifiers and build metadata
may be associated with a version.

### 8.2. Version Components

| Component | Conventional Meaning |
|-----------|----------------------|
| Major | Significant changes that may introduce incompatibility. |
| Minor | New functionality or compatible feature improvements. |
| Patch | Compatible defect corrections and smaller improvements. |
| Prerelease | Identifies a version preceding an associated normal release. |
| Build Metadata | Provides additional build identification information. |

### 8.3. Twain Versioning Strategy

Twain currently uses incremental application release
identifiers such as:

    3.0.4
    3.0.5
    3.0.6
    3.0.7
    3.0.8

Incremental releases may include:

- Defect corrections.
- New functionality.
- Architectural modernization.
- Dependency upgrades.
- User interface improvements.
- Performance improvements.
- Documentation updates.

Twain's current release numbering should not be
interpreted as a formal guarantee of strict
Semantic Versioning compatibility.

A formal compatibility and version increment policy
may be established as the application and its
extension interfaces mature.

### 8.4. Major Version Changes

A major version change may be appropriate when
Twain introduces significant changes affecting:

- Application architecture.
- Supported operating systems.
- Configuration compatibility.
- Custom module compatibility.
- Extension interfaces.
- Application installation compatibility.
- User workflows.

Major version changes should be deliberate rather
than automatically associated with the completion
of an individual development workstream.

### 8.5. Minor Version Changes

Minor version changes may be used to identify
significant compatible functionality improvements
or development milestones.

The exact criteria for minor version changes
should be established through the applicable
Twain release policy.

### 8.6. Patch Version Changes

Patch version changes currently support Twain's
incremental release strategy.

A patch-numbered release may contain more than
traditional defect corrections.

Release notes should communicate the actual
changes included in each release.

---

## 9. Git Version Height

### 9.1. Overview

Nerdbank.GitVersioning can calculate version
information using Git version height.

Version height is derived from applicable Git
history according to the configured versioning
rules.

It should not be interpreted as the total
number of commits in the repository.

### 9.2. Factors Affecting Version Height

Version height may be affected by:

- The configured base version.
- The commit containing applicable version changes.
- Git commit ancestry.
- Merge history.
- Version height offsets.
- Configured path filters.
- Configuration inheritance.
- Availability of required Git history.

### 9.3. Version Height Placement

The placement of calculated version height
within generated version information depends
on the applicable version configuration.

Different configurations may produce different
assembly, file, informational, or package
version formats.

### 9.4. Version Height Reset

Changing the applicable base version may
establish a new version height baseline.

The exact behavior should be determined from
the installed Nerdbank.GitVersioning version
and current configuration.

A change in version height does not necessarily
indicate a source control problem.

### 9.5. Version Height Offset

Version height offsets may be useful when
maintaining compatibility with established
version sequences.

Offsets should not be introduced without
understanding their effect on:

- Generated application versions.
- Package version ordering.
- Historical version continuity.
- Release reproducibility.
- Existing installations.

Version height offsets should not be routinely
modified during normal incremental development.

### 9.6. Commit Count Distinction

The following measurements represent different
concepts:

| Measurement | Description |
|-------------|-------------|
| Repository Commit Count | Number of commits included in a particular repository history calculation. |
| Development Cycle Commit Count | Number of commits associated with a development cycle. |
| Version Height | Value calculated according to applicable NBGV versioning rules. |
| Release Number | Application release identifier selected for distribution. |

These measurements should not be used
interchangeably.

---

## 10. Git Commit Identification

### 10.1. Overview

Git commit identifiers allow application builds
to be associated with specific source revisions.

This association is useful for:

- Defect investigation.
- Regression analysis.
- Release validation.
- Diagnostic reporting.
- Development build identification.
- Source code retrieval.
- Build reproducibility.

### 10.2. Full Commit Identifier

The complete Git commit identifier provides
a precise reference to a source control commit.

Full commit identifiers are particularly useful
in:

- Automated build records.
- Release manifests.
- Technical diagnostic reports.
- Source control investigations.

### 10.3. Abbreviated Commit Identifier

An abbreviated commit identifier provides a
shorter representation suitable for many
user-facing and diagnostic contexts.

Abbreviated identifiers should remain sufficiently
specific to identify the intended commit within
the applicable repository.

### 10.4. Commit Identification in Twain

Commit information may be presented through:

- Application About information.
- Diagnostic reports.
- Error reports.
- Automated build logs.
- Release preparation records.
- Informational version strings.

The exact current presentation locations
should be verified against the application
implementation.

### 10.5. Uncommitted Changes

A Git commit identifier identifies committed
source history.

It does not independently prove that a build
was produced from an unmodified working tree.

Development builds may contain:

- Modified tracked files.
- Untracked files.
- Local configuration changes.
- Locally generated resources.
- Uncommitted development changes.

Production releases should be built from
an explicitly identified source revision
using a controlled build environment.

---

## 11. Generated Version Information

### 11.1. Overview

Nerdbank.GitVersioning generates multiple
forms of version information.

These values serve different technical
and distribution purposes.

### 11.2. Assembly Version

Assembly version information forms part of
a .NET assembly's identity.

Assembly version configuration should consider:

- Assembly compatibility.
- Dependency resolution.
- Custom module compilation.
- Extension compatibility.
- Public interface compatibility.
- Version stability requirements.

Changing assembly versions unnecessarily
may complicate compatibility management.

### 11.3. File Version

File version information identifies a
compiled executable or library file.

File versions may be useful for:

- Operating system file properties.
- Diagnostic investigations.
- Installation verification.
- Build identification.
- Comparing distributed application files.

### 11.4. Informational Version

Informational version information may include:

- Base application version.
- Prerelease identifiers.
- Git commit information.
- Additional build metadata.

Informational versions are particularly
useful for detailed build identification.

They should not automatically be used as
package versions without confirming package
format compatibility.

### 11.5. Package Version

Package version information identifies a
distributable application or library package.

Velopack package versions must conform to
the requirements of the applicable
packaging infrastructure.

The selected package version should:

- Identify the intended Twain release.
- Support correct update ordering.
- Remain compatible with existing installations.
- Match applicable release documentation.
- Avoid unintended development identifiers.

### 11.6. Illustrative Version Relationships

| Version Type | Illustrative Value |
|--------------|--------------------|
| Base Version | 3.0.8 |
| Application Version | 3.0.8 |
| Assembly Version | 3.0.0.0 |
| File Version | 3.0.8.0 |
| Informational Version | 3.0.8+gabcdef1234 |
| Velopack Package Version | 3.0.8 |
| GitHub Release Tag | v3.0.8 |

These values are illustrative.

They do not represent verified generated
version information for the Twain 3.0.8
release.

Different version formats may legitimately
represent the same application release.

---

## 12. MSBuild Integration

### 12.1. Overview

Nerdbank.GitVersioning integrates with
MSBuild to generate version information
during application compilation.

This integration reduces the need to
manually maintain version attributes
throughout individual source files.

### 12.2. Build-time Version Generation

The build process may generate:

- Assembly version attributes.
- File version attributes.
- Informational version attributes.
- Package version properties.
- Git commit information.
- Additional generated version properties.

Generated properties depend on the
installed package version and applicable
configuration.

### 12.3. Project Configuration

Nerdbank.GitVersioning may be configured
through:

- Individual project package references.
- Shared build configuration.
- Directory.Build.props.
- Directory.Build.targets.
- Centralized package management.
- Repository-level version configuration.

The authoritative Twain configuration
should be obtained from the current
solution and project files.

### 12.4. Generated Source Files

Version generation may produce intermediate
source files within build output directories.

Generated files should not ordinarily be
modified manually.

Changes should instead be made through
the appropriate source-controlled
configuration.

### 12.5. Duplicate Assembly Attributes

Historical .NET projects may contain
manually maintained assembly attributes.

Modern SDK-style projects may generate
equivalent attributes automatically.

Potential conflicts include duplicate:

- AssemblyVersion attributes.
- AssemblyFileVersion attributes.
- AssemblyInformationalVersion attributes.

Duplicate attribute errors should be
resolved by identifying the authoritative
version generation mechanism.

Version attributes should not be disabled
indiscriminately without understanding
the resulting build behavior.

---

## 13. Multi-project Versioning

### 13.1. Overview

The Twain solution contains multiple
projects with distinct architectural
responsibilities.

These projects collectively form the
Twain application.

### 13.2. Solution Projects

| Project | General Responsibility |
|---------|------------------------|
| Twain.Core | Core processing, parsing, wiki communication, and shared application behavior. |
| Twain.CustomModules | Custom module compilation, execution, and expression evaluation. |
| Twain.Desktop | Desktop application hosting and initialization. |
| Twain.Diagnostics | Diagnostic infrastructure and troubleshooting support. |
| Twain.Tests | Automated regression testing. |
| Twain.UI | Avalonia user interface and presentation infrastructure. |

### 13.3. Shared Version Baseline

Projects distributed as part of the
same Twain application should generally
use a coordinated version baseline.

A shared baseline helps:

- Identify related application assemblies.
- Investigate dependency mismatches.
- Associate components with releases.
- Maintain consistent diagnostic information.
- Reduce manual version maintenance.

### 13.4. Independent Component Versioning

Independent component versioning may
be appropriate if Twain introduces:

- Independently distributed libraries.
- Public extension interfaces.
- External software development kits.
- Independently maintained plugins.
- Separately distributed application components.

Independent component versioning should
be introduced only when supported by
a defined architectural requirement.

### 13.5. Test Project Versioning

The automated test project may participate
in shared version generation.

However, test project version information
does not independently establish application
release identity.

Testing dependencies and test assemblies
should remain isolated from normal
application distribution where practical.

---

## 14. Git Branch Strategy

### 14.1. Overview

Git branches allow development and
release preparation to occur without
requiring every intermediate change
to be immediately incorporated into
the primary branch.

Branch strategy and version generation
should remain coordinated.

### 14.2. Main Branch

The main branch represents the primary
integrated Twain source history.

Changes incorporated into main should
satisfy the applicable development
and release requirements.

The main branch should remain in a
reasonably stable and usable state.

### 14.3. Release Development Branches

Twain may use version-specific development
or release branches for incremental
release preparation.

These branches allow:

- Focused release development.
- Incremental commits.
- Regression testing.
- Release stabilization.
- Separation from previously released code.
- Preparation of the next application version.

Branch names and creation procedures
should follow the applicable Twain
source control conventions.

### 14.4. Development Branches

Additional development branches may
be appropriate for:

- Larger architectural changes.
- Experimental functionality.
- Dependency migration.
- Significant refactoring.
- Isolated defect investigations.

Development branches should not
automatically be treated as public
release sources.

### 14.5. Branch Names and Version Numbers

A branch name may identify the intended
application release.

However, a branch name does not
independently establish the generated
application version.

The applicable version configuration
and Git history remain authoritative
for version generation.

### 14.6. Branch Merging

Before merging a release development
branch into main:

1. Confirm the intended source branch.
2. Confirm the intended target branch.
3. Review outstanding changes.
4. Verify application version configuration.
5. Resolve applicable merge conflicts.
6. Build the merged solution.
7. Execute the complete automated test suite.
8. Perform applicable manual validation.
9. Push the validated source revision.
10. Confirm the intended remote branch state.

The generated version should be checked
again following the merge.

### 14.7. Merge History

Merge operations may affect calculated
version information because they change
the applicable Git commit graph.

Version information generated before
a merge should not automatically be
assumed to match version information
generated after the merge.

---

## 15. Git Tags

### 15.1. Overview

Git tags identify specific source
control revisions.

Release tags provide a stable association
between a published application release
and its corresponding source revision.

### 15.2. Release Tag Convention

A conventional Twain release tag may
use the following format:

    v3.0.8

The exact naming convention should
remain consistent with the established
release workflow.

### 15.3. Tag Responsibilities

Release tags support:

- Release identification.
- Source revision retrieval.
- Historical release investigation.
- Automated release triggers.
- Version traceability.
- Release reproducibility.

### 15.4. Tags and Version Generation

Git tags and Nerdbank.GitVersioning
configuration serve related but
distinct purposes.

Creating a Git tag does not necessarily
change the configured base version.

Tags may affect public release behavior
when the applicable configuration
recognizes the corresponding Git
reference.

### 15.5. Tag Validation

Before creating or publishing a
release tag, verify:

- Intended release version.
- Intended source commit.
- Correct target branch.
- Successful build.
- Successful automated tests.
- Applicable manual validation.
- Existing tag availability.
- Consistency with release documentation.

### 15.6. Published Tag Stability

Tags associated with published releases
should generally remain stable.

Moving or deleting a published release
tag may compromise:

- Release traceability.
- Source archive consistency.
- Historical build reproduction.
- Automated workflow behavior.
- Diagnostic investigations.
- Distribution integrity.

Corrections should generally be
distributed through a new release
rather than silently changing the
source associated with an existing
published version.

---

## 16. Public Release Configuration

### 16.1. Overview

Nerdbank.GitVersioning supports configuration
that identifies Git references associated
with public release version behavior.

Public release configuration may affect
generated version formatting and
commit identifier inclusion.

### 16.2. Public Release Reference Specifications

The publicReleaseRefSpec configuration
property allows applicable Git references
to be identified using regular expressions.

Potential public release references
include:

- The main branch.
- Approved release branches.
- Version-specific release tags.

The actual reference specifications
must reflect Twain's release strategy.

### 16.3. Illustrative Reference Specifications

Examples include:

| Expression | Intended Reference |
|------------|--------------------|
| ^refs/heads/main$ | The main branch. |
| ^refs/heads/release/.*$ | Branches under a release naming hierarchy. |
| ^refs/tags/v.*$ | Tags beginning with the letter v. |

These expressions are illustrative.

Release reference expressions should
be sufficiently restrictive to avoid
unintentionally classifying unrelated
development references as public releases.

### 16.4. Public Release Status

Nerdbank.GitVersioning public release
status does not independently mean:

- A GitHub release has been published.
- A build has passed automated tests.
- A package has been generated.
- A release has been approved.
- An update is available to users.

Public release status is part of
version generation behavior.

Production publication remains a
separate release management decision.

### 16.5. Automated Workflow Context

Public release detection may depend
on the Git reference and build
environment available during compilation.

Branch-triggered, tag-triggered, and
pull request-triggered workflows may
provide different reference information.

The generated version should be
validated within the actual release
workflow environment.

---

## 17. Development Builds

### 17.1. Overview

Development builds are produced during
normal application implementation,
testing, and investigation.

Development builds may not correspond
to a published Twain release.

### 17.2. Development Build Identification

Development build identification may
include:

- Configured base version.
- Git commit information.
- Generated version height.
- Prerelease identifiers.
- Informational version metadata.

Development build identification should
allow developers to distinguish builds
produced from different source revisions.

### 17.3. Debug and Release Configurations

Debug and Release build configurations
represent compilation configurations.

They do not independently establish
whether an application build is a
public production release.

A Release configuration build may
still represent:

- A development build.
- A release candidate.
- An experimental build.
- An unpublished build.
- A locally modified build.

### 17.4. Local Build Validation

Local development builds should
continue to support:

- Application startup.
- Automated testing.
- Debugging.
- Representative editing workflows.
- Diagnostic version identification.

Local version generation should not
unnecessarily depend on access to
GitHub or a published release.

### 17.5. Distribution Restrictions

Development builds should not be
unintentionally distributed through
the normal production update source.

Distribution eligibility should be
controlled through release workflows,
package configuration, and update
source policy.

---

## 18. Prerelease Versions

### 18.1. Overview

Prerelease identifiers allow application
versions to be distinguished from
associated normal release versions.

Potential examples include:

    3.1.0-alpha
    3.1.0-beta
    3.1.0-rc.1

These examples represent possible
future versioning conventions.

They do not indicate that Twain
currently maintains these release
streams.

### 18.2. Prerelease Purposes

Prerelease versions may support:

- Early feature evaluation.
- Experimental functionality.
- Larger architectural migrations.
- Cross-platform testing.
- Release candidate validation.
- Limited user testing.

### 18.3. Version Precedence

Prerelease version precedence should
be evaluated using the applicable
versioning and packaging infrastructure.

Version ordering should not rely
on alphabetical string comparison.

### 18.4. GitHub Prerelease Designation

GitHub release prerelease designation
is distinct from a prerelease identifier
generated by Nerdbank.GitVersioning.

Both should remain coordinated when
prerelease distribution is introduced.

### 18.5. Velopack Compatibility

Prerelease version configuration must
be compatible with the applicable
Velopack packaging and update behavior.

Before introducing prerelease distribution,
validate:

- Package version format.
- Release channel configuration.
- Update source configuration.
- Version precedence.
- Stable release isolation.
- Migration between release streams.
- Existing installation compatibility.

---

## 19. Application Version Presentation

### 19.1. Overview

Application version information should
be presented consistently throughout
Twain.

Version presentation should distinguish
between user-facing release information
and detailed technical build information.

### 19.2. About Window

The About window should provide
appropriate application identification.

Potential information includes:

- Application name.
- Application version.
- Informational version.
- Git commit identifier.
- Target platform.
- Application architecture.
- Runtime information.
- Copyright and attribution information.
- Official repository information.

The actual currently displayed fields
should be verified against the About
window implementation.

### 19.3. User-facing Version Information

The primary application version
should remain concise and understandable.

For example:

    Twain 3.0.8

Additional technical information may
be presented separately where useful.

### 19.4. Technical Version Information

Detailed version information may
be useful when investigating:

- Development build defects.
- Release-specific regressions.
- Dependency compatibility.
- Custom module failures.
- Installation problems.
- Update failures.

Technical version information should
remain accessible without unnecessarily
complicating normal user interfaces.

### 19.5. Version Source Consistency

Application version information should
be obtained from an authoritative
version source.

Hard-coded version strings should
generally be avoided when equivalent
generated information is available.

User-facing version displays should
not independently maintain separate
release version values.

---

## 20. Diagnostic Integration

### 20.1. Overview

Application version information is
important when investigating defects
and reviewing diagnostic information.

Diagnostic reports should identify
the application build associated
with the reported behavior.

### 20.2. Diagnostic Version Fields

Potential diagnostic fields include:

| Field | Purpose |
|-------|---------|
| ApplicationVersion | Identifies the user-facing application release. |
| AssemblyVersion | Identifies the applicable assembly version. |
| FileVersion | Identifies the compiled application file version. |
| InformationalVersion | Provides detailed build version information. |
| GitCommitId | Identifies the associated committed source revision. |
| BuildConfiguration | Identifies the applicable compilation configuration. |
| RuntimeIdentifier | Identifies the applicable operating system and architecture. |
| RuntimeVersion | Identifies the applicable .NET runtime version. |

These fields represent proposed
diagnostic information rather than
a verified inventory of current
Twain diagnostic properties.

### 20.3. Error Reporting

Bug reports and diagnostic reports
should include sufficient version
information to determine whether
the reported behavior affects:

- A particular production release.
- A development build.
- A release candidate.
- A particular source revision.
- Multiple application versions.

### 20.4. Historical Defect Investigation

Version information may assist with
investigating:

- Twain-specific defects.
- Historical AutoWikiBrowser defects.
- Regression introductions.
- Dependency upgrade regressions.
- Release-specific behavior.
- Configuration migration problems.

Version information should be used
alongside source history and relevant
regression tests.

### 20.5. Sensitive Information

Version reporting should not expose:

- Authentication credentials.
- Private access tokens.
- Sensitive environment variables.
- Private configuration values.
- Unnecessary developer-specific paths.
- User profile credentials.

---

## 21. Velopack Integration

### 21.1. Overview

Velopack uses application package
version information to support
installation and update operations.

Nerdbank.GitVersioning provides
generated version information that
may be used during package preparation.

### 21.2. Version Responsibilities

| Component | Responsibility |
|-----------|----------------|
| Nerdbank.GitVersioning | Generates applicable application version information. |
| MSBuild | Incorporates version information into compiled application files. |
| Release Workflow | Selects and validates the version used for packaging. |
| Velopack | Assigns the selected package version to distribution assets. |
| Update Infrastructure | Evaluates available package versions and update eligibility. |

### 21.3. Package Version Selection

The version selected for Velopack
packaging should:

- Identify the intended release.
- Conform to supported package version formats.
- Remain consistent with application version information.
- Support correct update ordering.
- Avoid unintended development metadata.
- Remain compatible with existing installations.

The exact generated NBGV property
used for packaging should be
documented in the applicable
release workflow documentation.

### 21.4. Version Mismatch

Version mismatches may occur when:

- A packaging version is manually overridden.
- The wrong source branch is built.
- The base version has not been updated.
- An incorrect generated property is selected.
- A stale application build is packaged.
- The release tag identifies a different version.
- Development version metadata is used incorrectly.

Version mismatches should be
investigated before release publication.

### 21.5. Update Ordering

A new production package should
normally have a version that is
newer than the previously published
production package.

Reusing a previously published package
version may cause update discovery,
package caching, or release
identification problems.

Corrective releases should generally
use a new valid package version.

### 21.6. Application and Package Version Differences

The application assembly version,
file version, informational version,
and Velopack package version may
use different formats.

These differences are acceptable
when the values consistently identify
the intended release and satisfy
their respective technical requirements.

### 21.7. Related Documentation

Additional application packaging
and update information is documented
in:

[Velopack.md](Velopack.md)

---

## 22. GitHub Actions Integration

### 22.1. Overview

Nerdbank.GitVersioning supports automated
version generation within compatible
continuous integration environments.

Twain uses GitHub Actions for
applicable automated build and
release operations.

### 22.2. Git Repository Checkout

Version generation requires access
to the Git information needed by
the applicable configuration.

Automated workflows should ensure
that repository checkout provides
sufficient Git history and reference
information.

A commonly used checkout configuration
is:

```yaml
- name: Checkout repository
  uses: actions/checkout@v4
  with:
    fetch-depth: 0
```

This example is illustrative.

The authoritative GitHub Actions
version and checkout configuration
are maintained in the current
Twain workflow files.

### 22.3. Shallow Repository History

A shallow repository checkout may
omit history required for version
height calculation.

Potential consequences include:

- Version generation failure.
- Incomplete version calculation.
- Unexpected version height.
- Missing source revision information.
- Differences between local and automated builds.

Complete repository history should
be made available where required
by the versioning configuration.

### 22.4. Generated Build Properties

Nerdbank.GitVersioning may expose
generated version information to
compatible automated build environments.

Potential uses include:

- Application compilation.
- Package version selection.
- Build identification.
- Release asset naming.
- Release metadata preparation.
- Diagnostic build reporting.

The actual available properties
depend on the installed version
and cloud build configuration.

### 22.5. Workflow Version Validation

Automated release workflows should
validate:

- Configured base version.
- Generated application version.
- Selected package version.
- Source commit.
- Release tag.
- Public release status where applicable.
- Expected release channel.

Version validation should occur
before publishing distribution assets.

### 22.6. Workflow Environment Variables

Generated version information may
be transferred between workflow
steps using supported GitHub Actions
mechanisms.

Version values should not be
independently recalculated using
unrelated string manipulation when
authoritative generated values
are available.

### 22.7. Pull Request Workflows

Pull request workflows may use
temporary merge references or
other source control contexts.

Version information generated during
pull request validation may differ
from the final production build.

Pull request build versions should
not automatically be treated as
production package versions.

### 22.8. Release Workflow Documentation

Detailed GitHub Actions configuration
and workflow procedures are documented
separately.

---

## 23. Command-line Tooling

### 23.1. Overview

Nerdbank.GitVersioning provides the
nbgv command-line tool.

The tool may be used to inspect
and manage version configuration
and generated version information.

### 23.2. Global Tool Installation

The command-line tool may be
installed globally using:

```bash
dotnet tool install --global nbgv
```

A global installation is convenient
for local development but may
introduce tooling version differences
between development environments.

### 23.3. Local Tool Installation

A repository-local tool manifest
may provide more reproducible
tool version management.

Where a local tool manifest does
not already exist, one may be
created using:

```bash
dotnet new tool-manifest
```

The tool may then be installed using:

```bash
dotnet tool install nbgv
```

Existing tool manifests should be
reviewed before creating additional
configuration.

### 23.4. Tool Restoration

Repository-local tools may be
restored using:

```bash
dotnet tool restore
```

Automated workflows should restore
the applicable tool versions before
executing tool-dependent operations.

### 23.5. Version Inspection

Generated version information may
be inspected using:

```bash
nbgv get-version
```

For a repository-local installation,
the tool may also be invoked using:

```bash
dotnet tool run nbgv get-version
```

### 23.6. JSON Version Output

Machine-readable version information
may be obtained using:

```bash
nbgv get-version -f json
```

Machine-readable output may be
useful for:

- Automated workflow validation.
- Release metadata preparation.
- Package version selection.
- Diagnostic build records.
- Version comparison.

### 23.7. Updating the Base Version

Nerdbank.GitVersioning provides tooling
for updating version configuration.

An illustrative command is:

```bash
nbgv set-version 3.0.8
```

This command modifies applicable
version configuration.

Resulting changes should be reviewed
before being committed.

The current Twain release procedure
may instead use direct modification
of the applicable version.json file.

### 23.8. Release Preparation Tooling

Nerdbank.GitVersioning provides additional
commands for release preparation
and version management.

Commands that create branches,
modify configuration, or create
source control references should
not be introduced into the Twain
release process without reviewing
their exact behavior.

The existing Twain branch and
release procedures remain authoritative.

### 23.9. Command Documentation

Available commands and arguments
may be inspected using:

```bash
nbgv --help
```

Command availability and behavior
should be verified against the
installed tool version.

---

## 24. Normal Release Cycle

### 24.1. Overview

Twain follows an incremental release
strategy supported by source control,
automated testing, version generation,
application packaging, and update
distribution.

### 24.2. Beginning a Development Cycle

At the beginning of a new
development cycle:

1. Confirm the previous release state.
2. Establish the intended next release version.
3. Create or select the applicable development branch.
4. Update the applicable version configuration.
5. Review the version configuration changes.
6. Commit the version change separately where practical.
7. Verify generated version information.
8. Continue incremental development.

### 24.3. Development During the Cycle

During the development cycle:

- Implement focused changes.
- Maintain relevant regression tests.
- Build the application regularly.
- Execute automated tests.
- Commit changes incrementally.
- Preserve application usability.
- Investigate unexpected version generation behavior.

Version configuration should not
require modification for every
individual development commit.

### 24.4. Release Stabilization

Before release preparation:

1. Review outstanding defects.
2. Review completed development changes.
3. Confirm the intended application version.
4. Review release notes.
5. Build the solution.
6. Execute the complete automated test suite.
7. Perform applicable manual validation.
8. Confirm release readiness.

### 24.5. Integration into Main

The applicable release development
branch should be integrated into
main according to the established
Twain source control procedure.

After integration:

1. Verify the resulting source revision.
2. Verify generated version information.
3. Build the integrated solution.
4. Execute the complete automated test suite.
5. Push the validated source revision.
6. Confirm the intended remote repository state.

### 24.6. Release Identification

Release preparation should associate
the intended version with a
specific source revision.

The release tag, application version,
package version, and release notes
should consistently identify the
same release.

### 24.7. Packaging and Publication

After release identification:

1. Execute the applicable release workflow.
2. Validate generated version information.
3. Publish the application.
4. Generate Velopack distribution assets.
5. Review release asset completeness.
6. Review release notes.
7. Publish the approved GitHub release.
8. Validate installation and updating.

### 24.8. Post-release Validation

Post-release validation should confirm:

- The intended release is available.
- The correct installer is available.
- The correct update package is available.
- Existing installations discover the update.
- The application reports the correct version.
- Representative functionality operates correctly.

The detailed operational release
procedure is maintained separately
from this technology reference.

---

## 25. Off-cycle Releases

### 25.1. Overview

Off-cycle releases allow important
changes to be distributed outside
the normal release schedule.

Potential reasons include:

- Critical defects.
- Security corrections.
- Significant regressions.
- Application update failures.
- Important compatibility problems.
- Data preservation defects.

### 25.2. Version Selection

An off-cycle release should use
an appropriate new application
and package version.

Previously published version identifiers
should not normally be reused.

### 25.3. Source Revision Selection

An off-cycle release may be
prepared from:

- The current stable source revision.
- A dedicated corrective branch.
- An existing development branch
  when its changes are suitable
  for immediate distribution.

The selected source revision should
be explicitly identified.

### 25.4. Validation Requirements

Off-cycle releases remain subject
to applicable:

- Build validation.
- Automated regression testing.
- Manual application validation.
- Version consistency validation.
- Packaging validation.
- Installation validation.
- Update compatibility validation.

An accelerated release schedule
does not eliminate the need for
appropriate release validation.

### 25.5. Historical Example

Twain 3.0.7 was distributed as
an off-cycle release on
December 31, 2026.

The subsequent 3.0.8 development
cycle was established with an
extended release interval to
accommodate repository transition
and additional development work.

This illustrates the flexibility
of Twain's incremental release
strategy.

---

## 26. Repository Migration and Detachment

### 26.1. Overview

Nerdbank.GitVersioning depends on
applicable Git repository information
rather than the GitHub fork
relationship itself.

Repository migration and detachment
should therefore distinguish between:

- Git repository history.
- GitHub repository metadata.
- Repository ownership.
- Repository URLs.
- Git branch references.
- Git tags.
- Version configuration.
- Automated workflow configuration.
- Published release assets.

### 26.2. Fork Detachment

Detaching a GitHub repository from
its original fork network does
not inherently require changing
the application's version configuration.

However, the resulting repository
should be validated for:

- Commit history availability.
- Branch availability.
- Release tag availability.
- Version configuration preservation.
- Generated version consistency.
- Automated workflow operation.
- Release asset availability.
- Velopack update compatibility.

### 26.3. Repository Renaming

Renaming a repository may affect:

- Remote repository URLs.
- Automated workflow references.
- Release source configuration.
- Documentation links.
- Update source configuration.
- Issue reporting links.

Repository renaming should not
automatically require resetting
application version history.

### 26.4. Local Repository Relocation

Moving a local Git repository
to another directory does not
inherently change its Git commit
history or version configuration.

After relocation, verify:

- The Git repository remains available.
- The intended branch is selected.
- Remote repository configuration is correct.
- Version configuration remains available.
- The solution builds successfully.
- Generated version information is correct.
- Automated tests pass.

Developer-specific absolute paths
should not be required for
version generation.

### 26.5. Repository Cloning

Cloning the repository should
preserve the committed source
history available through the
selected clone configuration.

A shallow clone may not provide
sufficient history for all version
generation requirements.

A newly cloned development environment
should be validated for:

- Repository history availability.
- Branch and tag availability.
- Dependency restoration.
- Tool restoration.
- Application compilation.
- Version generation.
- Automated test execution.

### 26.6. Historical Twain Transition

Twain's transition to an independently
maintained repository provides a
historical example of repository
migration without an intended
application version reset.

Historical AutoWikiBrowser source
history and attribution remain
important parts of the project's
development record.

---

## 27. Git History Modification

### 27.1. Overview

Git history modifications may
affect Nerdbank.GitVersioning because
version generation can depend on
commit ancestry and source revision
identification.

### 27.2. History Modification Operations

Relevant Git operations include:

- Rebasing.
- Commit amendment.
- Commit squashing.
- History filtering.
- Force pushing.
- Cherry-picking.
- Repository history reconstruction.

These operations may change commit
identifiers, ancestry, or calculated
version information.

### 27.3. Published History

History associated with published
Twain releases should generally
remain stable.

Rewriting published release history
may compromise:

- Release traceability.
- Version reproducibility.
- Historical diagnostic information.
- Git tag consistency.
- Source archive consistency.
- Regression investigation.

### 27.4. Development History

History modification may be appropriate
for unpublished development branches
when consistent with the project's
source control practices.

Generated version information should
be reviewed after significant
history modifications.

### 27.5. Historical Attribution

Source history modifications should
not unnecessarily remove historical
copyright, authorship, or licensing
information.

Twain's independent project identity
does not eliminate attribution
obligations associated with inherited
AutoWikiBrowser source code.

---

## 28. Release Reproducibility

### 28.1. Overview

Release reproducibility concerns
the ability to identify and
reconstruct the source and build
configuration associated with a
distributed application release.

Nerdbank.GitVersioning supports release
traceability through generated
version and source revision information.

### 28.2. Required Build Information

Relevant reproducibility information
may include:

- Source commit identifier.
- Release tag.
- Version configuration.
- Generated application version.
- .NET SDK version.
- NuGet dependency versions.
- Nerdbank.GitVersioning version.
- Velopack version.
- Packaging tool version.
- Build configuration.
- Runtime identifier.
- Automated workflow configuration.

### 28.3. Source Revision Reproduction

A historical release source revision
may be retrieved using its
associated Git tag or commit
identifier.

Rebuilding the same source revision
should produce consistent version
information when the required Git
history, configuration, reference
context, and tooling are available.

### 28.4. Deterministic Build Distinction

Consistent version generation does
not independently guarantee that
two compiled application packages
will be byte-for-byte identical.

Build output may also depend on:

- Compiler versions.
- SDK versions.
- Dependency versions.
- Build environment.
- Generated resources.
- Native dependencies.
- Packaging timestamps.
- Digital signing.
- Operating system behavior.

Deterministic build requirements
should be evaluated separately
from version generation consistency.

### 28.5. Release Records

Release records should retain
sufficient information to identify
the source and configuration used
for production distribution.

Potential release records include:

- GitHub release information.
- Git tags.
- Automated workflow logs.
- Build artifacts.
- Release notes.
- Dependency records.
- Diagnostic version information.

---

## 29. Security Considerations

### 29.1. Overview

Version generation contributes to
application identification and
release traceability.

It does not independently establish
application authenticity or release
integrity.

### 29.2. Trusted Source Revisions

Production releases should be
generated from trusted source
revisions within the official
Twain repository.

Release preparation should verify:

- Intended source commit.
- Expected branch.
- Expected release tag.
- Reviewed version configuration.
- Applicable workflow configuration.
- Authorized release publication.

### 29.3. Version Configuration Integrity

Unexpected version configuration
changes should be investigated.

Unauthorized or incorrect changes
may affect:

- Application version identity.
- Update eligibility.
- Package version ordering.
- Release traceability.
- Automated workflow behavior.

### 29.4. Workflow Security

Automated version generation and
release workflows should use
appropriate repository permissions.

Workflow security should consider:

- Minimum required permissions.
- Trusted workflow dependencies.
- Controlled release triggers.
- Review of version configuration changes.
- Protection of release credentials.
- Protection of signing credentials.

### 29.5. Version Metadata Limitations

Version numbers and Git commit
identifiers do not independently
prove that a distributed executable
is authentic.

Additional assurance may require:

- Trusted distribution sources.
- Package integrity verification.
- Digital signatures.
- Controlled build infrastructure.
- Release provenance information.

### 29.6. Dependency Security

Nerdbank.GitVersioning and associated
build dependencies should be
reviewed for applicable security
advisories.

Build-time dependencies remain
security-relevant even when they
are not distributed with the
production application.

---

## 30. Upgrade Procedure

Nerdbank.GitVersioning upgrades should
be performed incrementally and
independently of unrelated architectural
changes where practical.

### 30.1. Pre-upgrade Review

Before upgrading:

1. Identify the installed NuGet package version.
2. Identify the installed nbgv tool version.
3. Review upstream release notes.
4. Review breaking changes.
5. Review configuration schema changes.
6. Review version height calculation changes.
7. Review generated property changes.
8. Review public release behavior changes.
9. Review cloud build integration changes.
10. Review .NET SDK compatibility.
11. Review MSBuild compatibility.
12. Review applicable licensing requirements.
13. Establish a known working version baseline.

The baseline should include generated
version information from a known
source revision.

### 30.2. Dependency Update

1. Update the applicable NuGet package references.
2. Update the command-line tool where appropriate.
3. Restore dependencies and tools.
4. Review version configuration compatibility.
5. Review generated assembly attributes.
6. Review generated MSBuild properties.
7. Rebuild the Twain solution.
8. Resolve compilation errors.
9. Review compiler warnings.
10. Execute the complete automated test suite.

### 30.3. Version Generation Validation

After updating:

1. Inspect generated version information.
2. Compare results with the established baseline.
3. Verify application version information.
4. Verify assembly version information.
5. Verify file version information.
6. Verify informational version information.
7. Verify Git commit identification.
8. Verify public release behavior.
9. Verify applicable development build behavior.

Unexpected version changes should
be investigated before accepting
the dependency upgrade.

### 30.4. Automated Workflow Validation

Validate:

- Repository checkout.
- Git history availability.
- Tool restoration.
- Version generation.
- Generated workflow properties.
- Application compilation.
- Automated test execution.
- Package version selection.
- Release asset naming.

### 30.5. Velopack Compatibility Validation

Verify that the upgraded versioning
infrastructure produces information
compatible with:

- Application publishing.
- Velopack packaging.
- Package version requirements.
- Existing release version ordering.
- Update discovery.
- Installation compatibility.

### 30.6. Completion

After successful validation:

- Update relevant documentation.
- Update applicable dependency records.
- Record significant versioning changes.
- Review automated workflow changes.
- Commit dependency changes separately
  where practical.
- Retain the ability to revert
  the upgrade if regressions are
  identified.

---

## 31. Regression Testing

### 31.1. Overview

Version generation behavior should
be validated when changes affect
application identity, source control
configuration, packaging, or release
infrastructure.

### 31.2. Automated Validation

Potential automated validation
areas include:

| Test Area | Expected Result |
|-----------|-----------------|
| Application version | Identifies the intended application release. |
| Assembly version | Conforms to the applicable assembly version policy. |
| File version | Contains valid generated version information. |
| Informational version | Contains applicable build identification information. |
| Commit identification | Identifies the intended committed source revision. |
| Package version | Conforms to distribution requirements. |
| Version ordering | New production releases compare correctly against previous releases. |
| About information | Presents the applicable application version. |
| Diagnostic reporting | Includes appropriate version identification. |
| Update presentation | Identifies the correct available application version. |

This table describes intended
validation coverage and does not
indicate that every listed scenario
currently has an automated test.

### 31.3. Build Integration Testing

Build integration validation may
include:

- Local Visual Studio builds.
- .NET command-line builds.
- Debug configuration builds.
- Release configuration builds.
- GitHub Actions builds.
- Tag-triggered builds.
- Application publishing.
- Velopack packaging.

### 31.4. Repository Configuration Testing

Repository-related validation may
include:

- A complete repository clone.
- Branch changes.
- Release branch merges.
- Release tag creation.
- Repository relocation.
- Repository renaming.
- Repository detachment.

### 31.5. Manual Validation

Manual validation remains useful
for confirming version information
presented through:

- Application About information.
- Operating system file properties.
- GitHub release information.
- Installer information.
- Update notifications.
- Diagnostic reports.

---

## 32. Validation Checklists

### 32.1. Beginning a Development Cycle

- [ ] The previous release state is confirmed.
- [ ] The intended next version is established.
- [ ] The appropriate development branch is selected.
- [ ] Version configuration is updated where required.
- [ ] Version configuration changes have been reviewed.
- [ ] Generated version information is correct.
- [ ] The version change is committed.
- [ ] The solution builds successfully.
- [ ] Automated tests pass.

### 32.2. Release Preparation

- [ ] The intended release version is confirmed.
- [ ] The intended source branch is confirmed.
- [ ] The intended source commit is confirmed.
- [ ] Version configuration is correct.
- [ ] Generated application version is correct.
- [ ] Generated file version is valid.
- [ ] Generated informational version is valid.
- [ ] Git commit identification is correct.
- [ ] Package version is correct.
- [ ] Package version is newer than the previous
      production release where applicable.
- [ ] Release tag is correct.
- [ ] Release notes identify the correct version.
- [ ] The complete automated test suite passes.
- [ ] Applicable manual validation is complete.

### 32.3. Automated Release Workflow

- [ ] The intended source revision is checked out.
- [ ] Required Git history is available.
- [ ] Required Git references are available.
- [ ] Versioning dependencies restore successfully.
- [ ] Required tools restore successfully.
- [ ] Version generation completes successfully.
- [ ] Generated workflow version values are correct.
- [ ] The selected package version is correct.
- [ ] Application compilation succeeds.
- [ ] Automated tests pass.
- [ ] Application publishing succeeds.
- [ ] Velopack packaging succeeds.
- [ ] Generated release assets identify the intended version.

### 32.4. Repository Migration

- [ ] Required Git history is preserved.
- [ ] Required branches are available.
- [ ] Required release tags are available.
- [ ] Version configuration is preserved.
- [ ] Repository remotes are correct.
- [ ] Generated version information is correct.
- [ ] The solution builds successfully.
- [ ] Automated tests pass.
- [ ] Automated workflows operate correctly.
- [ ] Historical releases remain available where required.
- [ ] Existing installations remain update-compatible.

### 32.5. Dependency Upgrade

- [ ] Current dependency versions are identified.
- [ ] Upstream release notes have been reviewed.
- [ ] A known working version baseline is established.
- [ ] Updated dependencies restore successfully.
- [ ] Version configuration remains compatible.
- [ ] Generated version information has been reviewed.
- [ ] Unexpected version changes have been investigated.
- [ ] The solution builds successfully.
- [ ] Automated tests pass.
- [ ] Automated workflows operate correctly.
- [ ] Velopack package generation operates correctly.
- [ ] Relevant documentation has been updated.

---

## 33. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Version generation fails. | Missing Git history, invalid configuration, or dependency failure. | Review build diagnostics, repository history, and version configuration. |
| Incorrect application version is generated. | Incorrect base version or configuration inheritance. | Review the applicable version.json files. |
| Version height is unexpected. | Changed commit ancestry, path filters, offsets, or incomplete history. | Review Git history and version height configuration. |
| Local and automated builds generate different versions. | Different Git references, history availability, or build configuration. | Compare source revisions, checkout configuration, and generated properties. |
| GitHub Actions version generation fails. | Shallow checkout or missing repository information. | Review checkout configuration and required Git history. |
| Duplicate assembly attributes are reported. | Historical manual attributes conflict with generated attributes. | Review assembly attribute generation and project configuration. |
| About window displays an incorrect version. | Hard-coded value or incorrect version source. | Review application version presentation logic. |
| Package version differs from application version. | Incorrect generated property or manual packaging override. | Review release workflow and packaging configuration. |
| Velopack does not offer a newer release. | Package version ordering or update source problem. | Review generated package version and previous release metadata. |
| Release tag identifies the wrong commit. | Incorrect tag creation or branch selection. | Review source revision and release preparation procedure. |
| Public release status is unexpected. | Incorrect reference specification or workflow reference context. | Review publicReleaseRefSpec and build environment information. |
| Version changes unexpectedly after a merge. | Changed Git ancestry or version configuration. | Inspect the merged history and generated version information. |
| Version changes unexpectedly after repository migration. | Missing history, references, or configuration. | Compare repository state with the pre-migration baseline. |
| nbgv command is unavailable. | Tool not installed or restored. | Review global or repository-local tool configuration. |
| Version configuration changes are ignored. | Incorrect configuration location or inheritance. | Review applicable project paths and version.json hierarchy. |
| Generated version contains unexpected metadata. | Development build or public release configuration. | Review generated version properties and release reference context. |
| A historical build cannot be reproduced. | Missing history, tooling, dependencies, or configuration. | Review historical release records and build environment requirements. |

Troubleshooting should distinguish
version generation problems from
application packaging, source control,
release publication, and update
infrastructure problems.

---

## 34. Known Limitations

Current versioning considerations include:

- Version generation depends on
  applicable Git repository information.
- Incomplete Git history may affect
  version generation.
- Git history modifications may
  change generated version information.
- A Git commit identifier does not
  identify uncommitted source changes.
- Branch names do not independently
  establish application versions.
- Git tags do not independently
  establish configured base versions.
- Public release status does not
  establish production release readiness.
- Application and package versions
  may use different valid formats.
- Version generation does not
  independently guarantee package authenticity.
- Consistent version generation does
  not guarantee byte-for-byte build
  reproducibility.
- Strict Semantic Versioning compatibility
  is not established solely through
  application version numbering.
- Additional release channels require
  explicit configuration and validation.
- Existing installation compatibility
  must be validated when version
  generation behavior changes.

These considerations should be reviewed
as Twain's release infrastructure
continues to evolve.

---

## 35. Future Improvements

The following improvements may be
considered during future development
cycles.

| ID | Improvement |
|----|-------------|
| NBGV-01 | Document the authoritative Twain version.json configuration. |
| NBGV-02 | Document generated version properties used by each release workflow. |
| NBGV-03 | Review version configuration consistency across solution projects. |
| NBGV-04 | Establish centralized application version presentation. |
| NBGV-05 | Expand Git commit identification in diagnostic reports. |
| NBGV-06 | Improve application version information in bug reports. |
| NBGV-07 | Establish automated application and package version consistency checks. |
| NBGV-08 | Establish automated release tag validation. |
| NBGV-09 | Establish automated source revision validation during release preparation. |
| NBGV-10 | Establish documented version generation baselines. |
| NBGV-11 | Evaluate repository-local versioning tool management. |
| NBGV-12 | Improve automated detection of incomplete Git history. |
| NBGV-13 | Improve public release reference validation. |
| NBGV-14 | Establish formal major, minor, and patch versioning criteria. |
| NBGV-15 | Evaluate prerelease version conventions. |
| NBGV-16 | Evaluate additional release channel versioning requirements. |
| NBGV-17 | Establish versioning requirements for future extension interfaces. |
| NBGV-18 | Evaluate independent component versioning where appropriate. |
| NBGV-19 | Improve historical release source traceability. |
| NBGV-20 | Evaluate automated release provenance records. |
| NBGV-21 | Improve release build reproducibility documentation. |
| NBGV-22 | Evaluate deterministic build requirements. |
| NBGV-23 | Expand versioning-related automated validation. |
| NBGV-24 | Improve versioning dependency upgrade validation. |
| NBGV-25 | Evaluate automated generation of release build manifests. |

These identifiers are local documentation
references and do not replace the
project's formal development task register.

Implementation is subject to development
priorities, architectural review,
compatibility requirements, and
distribution requirements.

The following related areas remain
separate development workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Registry and legacy profile migration.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Velopack distribution modernization.
- GitHub Actions workflow modernization.
- Application diagnostic infrastructure.
- Application notification modernization.
- Build, packaging, and release procedures.

---

## 36. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
- Code Health Assessment.
- Change Control Log.
- Developer and Contributor Guide.
- Build, Packaging, and Release Procedures.
- Installation and Updating Guide.
- Troubleshooting and Diagnostics Guide.
- Documentation Standards and Templates.

Related development documentation:

- [Monaco Editor](Monaco.md)
- [Roslyn](Roslyn.md)
- [Avalonia](Avalonia.md)
- [NUnit](NUnit.md)
- [Velopack](Velopack.md)
- [GitHub Actions](GitHubActions.md)
- [.NET](DotNet.md)

External documentation:

- [Nerdbank.GitVersioning Documentation](https://dotnet.github.io/Nerdbank.GitVersioning/)
- [Nerdbank.GitVersioning GitHub Repository](https://github.com/dotnet/Nerdbank.GitVersioning)
- [Nerdbank.GitVersioning Releases](https://github.com/dotnet/Nerdbank.GitVersioning/releases)
- [Nerdbank.GitVersioning NuGet Package](https://www.nuget.org/packages/Nerdbank.GitVersioning)
- [nbgv Command-line Tool](https://www.nuget.org/packages/nbgv)
- [Semantic Versioning](https://semver.org/)
- [Git Documentation](https://git-scm.com/doc)
- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [GitHub Releases Documentation](https://docs.github.com/en/repositories/releasing-projects-on-github)
- [MSBuild Documentation](https://learn.microsoft.com/visualstudio/msbuild/msbuild)
- [.NET Tool Documentation](https://learn.microsoft.com/dotnet/core/tools/global-tools)
- [Velopack Documentation](https://docs.velopack.io/)

---

## 37. Document Maintenance

This document should be reviewed
whenever changes materially affect
Twain's version generation, source
control, build, or release
infrastructure.

Relevant changes include:

- Nerdbank.GitVersioning dependency upgrades.
- Command-line tool upgrades.
- Version configuration changes.
- Version height calculation changes.
- Assembly version policy changes.
- Application version presentation changes.
- Git branch strategy changes.
- Git tag convention changes.
- Repository migration.
- Repository renaming.
- GitHub Actions workflow changes.
- .NET SDK upgrades.
- MSBuild configuration changes.
- Velopack packaging changes.
- Release channel changes.
- Release numbering policy changes.
- Diagnostic version reporting changes.
- Build reproducibility requirements.
- Release provenance requirements.

The document should distinguish
implemented functionality from
proposed or planned improvements.

Historical versioning information
should be retained where it
provides useful migration,
compatibility, attribution, or
troubleshooting context.

### 37.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial Nerdbank.GitVersioning development documentation following modernization of application version generation, establishment of incremental releases, and transition to an independently maintained Twain repository. |
