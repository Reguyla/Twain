
# Velopack

## 1. Overview

Twain uses Velopack as its application packaging, installation,
distribution, and update framework.

Velopack replaces the legacy application update infrastructure
inherited from AutoWikiBrowser and provides a modern approach
to distributing and maintaining desktop application installations.

Within Twain, Velopack supports:

- Application packaging.
- Application installation.
- Application distribution.
- Installed version identification.
- Application update discovery.
- Update downloading.
- Update installation.
- Application restart following an update.
- Release asset generation.
- Integration with GitHub-hosted releases.

Velopack provides the foundation for Twain's continuing
incremental release and application distribution strategy.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | Velopack |
| Website | https://velopack.io/ |
| Documentation | https://docs.velopack.io/ |
| Repository | https://github.com/velopack/velopack |
| Distribution | NuGet and .NET command-line tools |
| License | MIT |
| Twain Target Framework | .NET 10 |
| Primary Distribution Platform | GitHub Releases |
| Previous Technology | AWBUpdater |

### 2.1. Principal Components

| Component | Purpose |
|-----------|---------|
| Velopack | Application-side installation and update integration. |
| vpk | Command-line tooling used to package and distribute applications. |
| UpdateManager | Application-side update discovery, downloading, and application infrastructure. |
| VelopackApp | Application lifecycle integration and initialization infrastructure. |
| Update Source | Infrastructure identifying the location of available application updates. |
| Release Assets | Packages, installers, and metadata generated for application distribution. |

The authoritative installed package and tooling versions are
maintained in the applicable project files, tool manifests,
and build workflow configuration.

### 2.2. Version Compatibility

Velopack includes both application-side libraries and
packaging tools.

These components should use compatible versions.

Dependency upgrades should consider:

- Application-side NuGet package versions.
- Packaging tool versions.
- Release metadata compatibility.
- Existing application installations.
- Previously published release packages.
- Supported operating systems.
- Update compatibility between application versions.

Updating the packaging tool independently of the application
library should be evaluated carefully.

---

## 3. Licensing

Velopack is distributed under the MIT License.

The upstream repository and licensing information are
available at:

https://github.com/velopack/velopack

Twain must preserve applicable third-party copyright
notices and licensing information when distributing
Velopack components.

Dependency reviews should consider:

- Velopack library licensing.
- Packaging tool licensing.
- Associated runtime dependencies.
- Native component licensing.
- Transitive dependency licensing.
- Applicable third-party notices.

The use of Velopack does not change Twain's existing
licensing and attribution obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Update Infrastructure

The original AutoWikiBrowser application included a
separate updater application known as AWBUpdater.

The historical updater was responsible for supporting
application update operations within the original
AutoWikiBrowser distribution architecture.

This infrastructure was associated with the historical
Windows-specific application implementation.

### 4.2. Migration to Velopack

Twain replaces the historical AWBUpdater infrastructure
with Velopack.

The objectives of this migration include:

- Modernizing application installation.
- Simplifying application distribution.
- Improving application update reliability.
- Supporting incremental releases.
- Reducing maintenance of custom updater infrastructure.
- Integrating application updates with GitHub Releases.
- Improving the user update experience.
- Supporting future cross-platform distribution.
- Establishing consistent release packaging procedures.

### 4.3. Independent Repository Transition

Twain originated from an AutoWikiBrowser repository fork
and subsequently transitioned to an independently
maintained GitHub repository.

Application distribution and update infrastructure
should reference the appropriate Twain repository
and release assets.

Repository changes must be evaluated for their potential
impact on:

- Existing installations.
- Update discovery.
- Release asset availability.
- Historical releases.
- Repository URLs.
- Update source configuration.
- Automated packaging workflows.
- Application identity.

Historical AutoWikiBrowser distribution information
should be retained where it provides useful migration
or compatibility context.

---

## 5. Twain Architecture

### 5.1. Project Responsibilities

Velopack-related functionality is associated with
application hosting, presentation, packaging, and
release infrastructure.

| Component | Responsibility |
|-----------|----------------|
| Twain.Desktop | Application startup, hosting, and applicable Velopack lifecycle initialization. |
| Twain.UI | Presentation of update availability, release information, progress, and user update actions. |
| Twain.Core | Shared application functionality and update-related abstractions where applicable. |
| Twain.Diagnostics | Collection and reporting of applicable update and installation diagnostics. |
| GitHub Actions | Automated building, publishing, packaging, and release preparation. |
| GitHub Releases | Hosting application installers, update packages, release metadata, and release notes. |
| Nerdbank.GitVersioning | Generation of application version information used by the release process. |

This table describes architectural responsibilities
rather than an exhaustive inventory of current
Velopack implementation locations.

### 5.2. Distribution Architecture

The general application distribution workflow is:

```mermaid
flowchart TD
    A[Twain Source Code]
    B[Git and Version Configuration]
    C[Build and Automated Tests]
    D[Application Publishing]
    E[Velopack Packaging]
    F[GitHub Release Assets]
    G[Application Installation]
    H[Installed Twain Application]
    I[Update Discovery]
    J[Download and Apply Update]

    A --> C
    B --> C
    C --> D
    D --> E
    E --> F
    F --> G
    G --> H
    H --> I
    F --> I
    I --> J
    J --> H
```

This diagram represents the conceptual distribution
workflow rather than the exact implementation of
the current GitHub Actions workflows.

### 5.3. Separation of Responsibilities

Application update functionality should distinguish
between:

- Application version identification.
- Update discovery.
- Update eligibility.
- Release information retrieval.
- Update downloading.
- Update installation.
- User notification.
- Application restart.
- Diagnostic reporting.

User interface components should not unnecessarily
duplicate packaging or update management logic.

---

## 6. Application Identity

### 6.1. Overview

Application identity allows Velopack to associate
an installed application with its corresponding
distribution and update packages.

Application identity is particularly important when
renaming, relocating, or restructuring a project.

### 6.2. Identity Information

Relevant application identity information may include:

| Property | Purpose |
|----------|---------|
| Package ID | Identifies the application package. |
| Application Title | Identifies the application to users. |
| Application Version | Identifies the distributed application version. |
| Executable Name | Identifies the application executable. |
| Publisher | Identifies the application publisher. |
| Runtime Identifier | Identifies the target operating system and architecture. |
| Update Channel | Identifies the applicable release stream. |
| Update Source | Identifies the location of available updates. |

The authoritative values are maintained in the
application configuration and packaging workflows.

### 6.3. Package Identity Stability

The application package identifier should remain
stable across normal Twain releases.

Changing package identity may affect:

- Existing application installations.
- Update compatibility.
- Installation directories.
- Application shortcuts.
- Operating system application registration.
- User configuration.
- Uninstallation behavior.

Package identity changes should be treated as
potentially breaking distribution changes.

### 6.4. Repository Identity

GitHub repository identity and Velopack package
identity represent different concepts.

Changing the GitHub repository name, ownership,
or fork relationship does not necessarily require
changing the Velopack package identifier.

However, repository changes may affect update
discovery and release asset retrieval.

Repository transitions should therefore include
explicit update compatibility validation.

---

## 7. Application Versioning

### 7.1. Overview

Twain uses Nerdbank.GitVersioning to generate
application version information.

Velopack uses applicable package version information
to identify and compare distributed application
versions.

Version generation and application packaging should
remain coordinated.

### 7.2. Version Information

Relevant version concepts include:

| Term | Description |
|------|-------------|
| Application Version | Version presented by the application. |
| Assembly Version | Version associated with a compiled .NET assembly. |
| File Version | Version associated with an executable or library file. |
| Informational Version | Version information that may include additional source control metadata. |
| Package Version | Version assigned to a distributed Velopack package. |
| Release Tag | Git reference associated with a particular release. |
| Installed Version | Version associated with the current application installation. |
| Available Version | Version identified through update discovery. |

These version values may use different formats
while representing the same underlying release.

### 7.3. Version Consistency

Release preparation should verify consistency between:

- Nerdbank.GitVersioning configuration.
- Generated application version information.
- Velopack package version.
- GitHub release tag.
- GitHub release title.
- Release notes.
- Installer identification.
- Application About information.

Inconsistent version information may cause confusion
or incorrect update behavior.

### 7.4. Version Ordering

New production releases should use package versions
that are newer than the previously published
production version.

Version comparison should use the applicable
versioning infrastructure rather than simple
alphabetical string comparison.

### 7.5. Versioning Documentation

Detailed version generation and source control
versioning behavior are documented separately in:

Nerdbank.GitVersioning.md

---

## 8. Application Publishing

### 8.1. Overview

Application publishing prepares compiled Twain
application files for distribution.

Publishing and Velopack packaging represent
separate stages of the release process.

### 8.2. Publishing Workflow

The general publishing workflow includes:

1. Restore application dependencies.
2. Build the Twain solution.
3. Execute automated tests.
4. Select the release configuration.
5. Select the target runtime identifier.
6. Publish the desktop application.
7. Validate the published application.
8. Provide the published files to Velopack.
9. Generate distribution packages.

### 8.3. Deployment Configuration

Relevant .NET deployment configurations include:

| Configuration | Description |
|---------------|-------------|
| Self-contained | Includes the required .NET runtime. |
| Framework-dependent | Requires an appropriate .NET runtime to be available separately. |
| Single-file | Bundles application components into a single executable where supported. |
| Runtime-specific | Targets a particular operating system and architecture. |

The current Twain publishing configuration is
maintained in the applicable project files and
release workflows.

### 8.4. Published Application Validation

The published application should be validated
before it is accepted as a release candidate.

Validation should consider:

- Application startup.
- Required assemblies.
- Native dependencies.
- Embedded resources.
- Avalonia initialization.
- Monaco Editor initialization.
- Custom module compilation.
- Configuration persistence.
- Wiki authentication.
- Representative editing operations.

Successful solution compilation does not guarantee
that the published application will operate correctly.

---

## 9. Velopack Packaging

### 9.1. Overview

Velopack packaging converts published application
files into distributable installation and update
assets.

Packaging should use validated application
publish output.

### 9.2. Packaging Tool

Velopack provides the vpk command-line tool
for application packaging and release operations.

The installed tool version should be compatible
with the Velopack application library.

Tool installation and invocation should be
reproducible through the applicable development
environment or automated workflows.

### 9.3. Packaging Configuration

Packaging configuration may include:

- Package identifier.
- Package version.
- Application title.
- Publisher information.
- Main executable.
- Published application directory.
- Output directory.
- Runtime identifier.
- Update channel.
- Application icon.
- Installation options.
- Signing configuration.
- Release metadata.

The authoritative packaging arguments are maintained
in the applicable release workflow.

### 9.4. Illustrative Packaging Command

A general Velopack packaging command may resemble:

```powershell
vpk pack `
    --packId Twain `
    --packVersion <version> `
    --packDir <publish-directory> `
    --mainExe <application-executable> `
    --outputDir <release-directory>
```

This command is illustrative.

The exact command-line arguments, package identity,
executable name, and directory configuration must
be obtained from the current Twain release workflow.

### 9.5. Packaging Output

Velopack may generate several types of release assets.

| Asset Type | Purpose |
|------------|---------|
| Installer | Supports initial application installation. |
| Full Package | Contains the application files required for a complete package update. |
| Delta Package | Contains applicable differences between application package versions. |
| Release Metadata | Identifies available packages and associated version information. |
| Portable Distribution | Provides a non-installed distribution where supported and configured. |

Generated assets depend on the Velopack version,
target platform, and packaging configuration.

Not every listed asset type is necessarily generated
by the current Twain release workflow.

### 9.6. Asset Integrity

Generated release assets should not be manually
modified after packaging.

Manual modification may invalidate:

- Package integrity information.
- Release metadata.
- Digital signatures.
- Delta package relationships.
- Update compatibility.

If packaged application content requires modification,
the application should be republished and repackaged.

---

## 10. GitHub Releases Integration

### 10.1. Overview

Twain uses GitHub Releases as its application
distribution platform.

GitHub Releases provides a central location for:

- Application installers.
- Update packages.
- Release metadata.
- Release notes.
- Historical releases.
- Release version information.

### 10.2. Release Assets

Release assets should include the files required
by the configured Velopack distribution process.

Required assets should be determined from the
current packaging configuration and generated
release output.

Application source code archives automatically
generated by GitHub are distinct from Velopack
application distribution packages.

### 10.3. Draft Releases

Draft releases allow release information and
distribution assets to be prepared before
public publication.

Draft releases may be used to:

- Prepare release notes.
- Upload generated assets.
- Verify version information.
- Review package availability.
- Confirm release completeness.
- Complete release validation.

Draft releases should not be assumed to be
available to ordinary application update discovery.

### 10.4. Published Releases

Publishing a release makes its applicable
distribution assets available to users.

Before publishing, verify:

- Release tag.
- Release version.
- Release title.
- Release notes.
- Installer availability.
- Update package availability.
- Required release metadata.
- Asset completeness.
- Applicable release channel.
- Prerelease designation.

### 10.5. Prereleases

GitHub supports identifying releases as prereleases.

Prerelease distribution may be useful for:

- Development builds.
- Preview releases.
- Release candidates.
- Experimental functionality.
- Limited testing.

GitHub prerelease designation and Velopack update
channel configuration are related but distinct concepts.

The update source must be configured appropriately
to determine whether prerelease packages are eligible
for discovery.

### 10.6. Historical Releases

Historical releases provide useful information for:

- Application version history.
- Regression investigation.
- Update compatibility testing.
- Release note reference.
- Distribution troubleshooting.
- Recovery from release problems.

Historical release assets should not be removed
without considering their effect on existing
installations and update package relationships.

---

## 11. Application Installation

### 11.1. Initial Installation

Users may install Twain using the applicable
installer distributed through GitHub Releases.

The installation process should establish:

- Application files.
- Installation metadata.
- Application identity.
- Applicable shortcuts.
- Update infrastructure.
- Required runtime components included in the package.

Installation behavior depends on the target
operating system and packaging configuration.

### 11.2. Installation Location

Installation locations may vary according to:

- Operating system.
- Package identity.
- Velopack configuration.
- Installation type.
- User permissions.
- Existing installation state.

Application code should not unnecessarily assume
a fixed installation directory.

### 11.3. Application Data

User-generated application data should remain
separate from replaceable application files.

Examples include:

- Application preferences.
- Appearance settings.
- Saved profiles.
- Custom module configuration.
- Saved Find and Replace rules.
- Diagnostic information.
- User-created files.
- Workspace configuration.

Application updates should not unnecessarily
overwrite or remove user configuration.

### 11.4. Existing Installations

Installing a new application package over an
existing installation should be evaluated for:

- Package identity compatibility.
- Installed version compatibility.
- User configuration preservation.
- Application shortcut behavior.
- Update infrastructure compatibility.

### 11.5. Uninstallation

Uninstallation should remove the installed
application according to the applicable
Velopack behavior.

User data retention and removal behavior should
be documented separately where appropriate.

Application uninstallation should not be assumed
to remove all user-generated configuration or data.

---

## 12. Application Lifecycle Integration

### 12.1. Overview

Velopack provides application lifecycle integration
for installation and update operations.

Application initialization should account for
Velopack-specific lifecycle requirements.

### 12.2. VelopackApp Initialization

Velopack application initialization should occur
at the appropriate stage of desktop application
startup.

A general initialization pattern may resemble:

```csharp
VelopackApp.Build().Run();
```

This example illustrates the standard initialization
concept rather than the complete Twain startup
implementation.

The authoritative initialization sequence is
maintained in the Twain desktop application host.

### 12.3. Lifecycle Events

Depending on the platform and Velopack version,
application lifecycle integration may support
events associated with:

- Initial installation.
- First application execution.
- Application updates.
- Application restart.
- Application uninstallation.

Lifecycle handlers should remain focused and
should not unnecessarily delay application startup.

### 12.4. Startup Safety

Application startup should remain reliable when:

- No update is available.
- The update source is unavailable.
- Network connectivity is unavailable.
- An update was recently installed.
- The application is running from a development build.
- The application is not installed through Velopack.

Update infrastructure should not unnecessarily
prevent normal application initialization.

---

## 13. Update Discovery

### 13.1. Overview

Update discovery identifies whether a newer
eligible application package is available.

The discovery process generally includes:

1. Determine the current installed version.
2. Identify the configured update source.
3. Retrieve applicable release information.
4. Evaluate available package versions.
5. Determine update eligibility.
6. Report update availability to the application.

### 13.2. Update Source

Twain uses GitHub-hosted release information
as its application update source.

Update source configuration should identify the
appropriate Twain repository and applicable
release stream.

Repository URLs and update source configuration
should be reviewed whenever the distribution
repository changes.

### 13.3. Update Manager

Velopack provides UpdateManager infrastructure
for discovering and managing available updates.

Relevant responsibilities include:

- Identifying installation state.
- Checking for available updates.
- Identifying eligible update packages.
- Downloading required packages.
- Applying downloaded updates.

Application-specific update policy and user
interface behavior should remain separate from
the underlying package management operations.

### 13.4. Update Check Timing

Update checks may occur at appropriate points
during application operation.

Potential update check triggers include:

- Application startup.
- Manual update requests.
- Periodic background checks.
- User-requested refresh operations.

Update check timing should avoid unnecessary
network activity and disruption of editing workflows.

### 13.5. Development Builds

Applications executed directly from Visual Studio
or unpublished development output may not have
the same installation metadata as Velopack-installed
applications.

Update functionality should account for this
difference.

Development builds should not attempt to apply
installation-specific updates when the required
installation context is unavailable.

### 13.6. Update Discovery Failures

Update discovery may fail because of:

- Network connectivity problems.
- GitHub service availability.
- Incorrect repository configuration.
- Missing release assets.
- Invalid release metadata.
- API rate limiting.
- Package version incompatibility.
- Update channel mismatch.

An update discovery failure should be distinguishable
from a successful check that identifies no available
update.

---

## 14. Update Presentation

### 14.1. Overview

Twain provides application-level presentation of
available updates.

Update presentation should provide sufficient
information for users to make an informed
installation decision.

### 14.2. Update Information

Available update information may include:

- Currently installed version.
- Available version.
- Release date.
- Release notes.
- Download availability.
- Download progress.
- Update status.
- Restart requirements.

Only information available from the applicable
release and update infrastructure should be
presented as confirmed.

### 14.3. Update Actions

Applicable user actions may include:

| Action | Purpose |
|--------|---------|
| View Release Notes | Displays information about the available release. |
| Upgrade | Downloads and applies the available application update. |
| Cancel | Closes or cancels the applicable update interaction. |
| Check for Updates | Requests discovery of available application updates. |

Additional update actions may be introduced as
the update presentation infrastructure evolves.

### 14.4. User Experience

Update presentation should:

- Clearly identify the available version.
- Explain whether an application restart is required.
- Avoid unnecessarily interrupting article processing.
- Provide understandable progress information.
- Provide useful error information.
- Preserve normal application functionality when
  an optional update is declined.

### 14.5. Active Editing Sessions

Application updates may require Twain to close
and restart.

Before applying an update, the application should
consider:

- Unsaved article modifications.
- Active processing operations.
- Pending edit requests.
- Active list generation.
- Unsaved configuration.
- Custom module execution.
- Background operations.

Update installation should not unnecessarily
cause loss of user work.

---

## 15. Release Notes

### 15.1. Overview

Release notes provide information about changes
included in a distributed application version.

Release notes are particularly important for
Twain's incremental release strategy.

### 15.2. Release Notes Content

Release notes may include:

- New functionality.
- Enhancements.
- Defect corrections.
- Performance improvements.
- Security improvements.
- Dependency upgrades.
- Compatibility changes.
- Architectural changes relevant to users.
- Known limitations.
- Breaking changes.
- Migration requirements.

Release notes should distinguish user-facing
changes from internal development changes
where practical.

### 15.3. Available Update Release Notes

Twain provides access to release notes associated
with an available application update.

The release notes presented to users should
correspond to the version being offered.

### 15.4. Installed Version Release Notes

Access to release notes for the currently
installed version is a planned enhancement.

This functionality should be independent of
whether a newer application version is available.

Potential implementation approaches include:

- Packaging release notes with the application.
- Maintaining version-specific release note resources.
- Retrieving matching GitHub release information.
- Providing access through the About interface.

The implementation should ensure that displayed
release notes correspond to the installed version.

### 15.5. Release Notes Availability

Failure to retrieve release notes should not
necessarily prevent an otherwise valid application
update from being discovered.

The application should clearly indicate when
release information is unavailable.

---

## 16. Update Downloading

### 16.1. Overview

After an available update has been accepted,
Velopack manages retrieval of the required
application update packages.

### 16.2. Full Packages

Full update packages contain the application
content required for a complete package update.

Full packages may be used when:

- Delta packages are unavailable.
- Delta packages are incompatible.
- The installed version cannot use an applicable
  delta update.
- The update infrastructure selects a full package.

### 16.3. Delta Packages

Delta packages may reduce update download size
by distributing differences between applicable
application package versions.

Delta package availability depends on:

- Packaging configuration.
- Previous package availability.
- Version relationships.
- Target platform.
- Velopack capabilities.
- Package compatibility.

The application should not assume that every
update can use a delta package.

### 16.4. Download Progress

Update downloading may require presentation of:

- Current download status.
- Download progress.
- Downloaded data.
- Remaining data where available.
- Completion information.
- Error information.

Progress reporting should remain responsive
without unnecessarily overwhelming the user
interface with frequent updates.

### 16.5. Download Failures

Potential download failures include:

- Interrupted network connectivity.
- Unavailable release assets.
- Insufficient disk space.
- File access restrictions.
- Package integrity failures.
- Update source errors.

Failed downloads should not be presented as
successfully installed updates.

Where supported, the user should be able to
retry the operation.

---

## 17. Applying Updates

### 17.1. Overview

Applying an update replaces the installed
application with the selected newer version.

The update process may require application
shutdown and restart.

### 17.2. Update Application Workflow

The general update workflow is:

```mermaid
flowchart TD
    A[Installed Twain Application]
    B[Check for Updates]
    C{Eligible Update Available?}
    D[Continue Normal Operation]
    E[Present Update Information]
    F{User Accepts Update?}
    G[Download Update]
    H{Download Successful?}
    I[Report Failure]
    J[Prepare Application Shutdown]
    K[Apply Update]
    L[Restart Application]
    M[Validate Installed Version]

    A --> B
    B --> C
    C -->|No| D
    C -->|Yes| E
    E --> F
    F -->|No| D
    F -->|Yes| G
    G --> H
    H -->|No| I
    H -->|Yes| J
    J --> K
    K --> L
    L --> M
```

This diagram represents the general intended
update workflow rather than the exact current
application control flow.

### 17.3. Application Shutdown

Before applying an update, Twain should
appropriately conclude or cancel active
application operations.

Relevant considerations include:

- Unsaved article content.
- Active API requests.
- Pending edits.
- Background tasks.
- Open dialogs.
- Configuration persistence.
- Diagnostic resource cleanup.

### 17.4. Application Restart

Following successful update application,
Twain may be restarted through the applicable
Velopack infrastructure.

The restarted application should:

- Initialize successfully.
- Identify the installed version correctly.
- Restore applicable user configuration.
- Preserve existing profiles.
- Initialize the workspace.
- Restore supported appearance preferences.
- Resume normal application functionality.

### 17.5. Post-update Validation

A successful update operation should be
validated through representative application
functionality.

Update installation success does not independently
guarantee that every application feature
operates correctly.

---

## 18. Update Policy

### 18.1. Overview

Update policy determines how available releases
are presented and whether particular update
actions are required.

Update policy is an application-level
responsibility and should be distinguished
from Velopack package management.

### 18.2. Optional Updates

Optional updates allow users to continue
using their installed application version
without immediately installing a newer release.

Optional updates may include:

- New functionality.
- User interface improvements.
- Routine defect corrections.
- General performance improvements.
- Incremental modernization changes.

### 18.3. Mandatory Updates

Mandatory update support is a planned
application enhancement.

Potential reasons for mandatory updates include:

- Critical security vulnerabilities.
- Significant data corruption defects.
- Serious application reliability problems.
- Breaking external API changes.
- Incompatible service requirements.

Mandatory update behavior has not been
established solely by the adoption of Velopack.

### 18.4. Update Classification

Potential future update classifications include:

| Classification | Intended Purpose |
|----------------|------------------|
| Routine | Normal incremental application release. |
| Recommended | Release containing important improvements or corrections. |
| Critical | Release addressing a significant defect or security concern. |
| Mandatory | Release subject to an explicitly defined required update policy. |

These classifications represent potential
future application policy.

Their inclusion does not indicate that
they are currently implemented.

### 18.5. Mandatory Update Considerations

Before implementing mandatory updates,
Twain should establish requirements concerning:

- Update classification metadata.
- Minimum supported versions.
- Offline application behavior.
- Network failures.
- Update installation failures.
- Active editing sessions.
- User work preservation.
- Administrative control.
- Security and authenticity of policy information.
- Recovery from incorrect mandatory update metadata.

Mandatory update behavior should not be
implemented solely through user interface
restrictions without an appropriate policy
and recovery architecture.

---

## 19. Release Channels

### 19.1. Overview

Release channels allow different application
release streams to be maintained independently.

Velopack supports channel-related distribution
configuration.

### 19.2. Potential Release Channels

| Channel | Intended Purpose |
|---------|------------------|
| Stable | Normal production application releases. |
| Preview | Releases intended for early evaluation. |
| Beta | Releases intended for broader testing before production. |
| Development | Experimental or development-oriented releases. |

These channels represent potential distribution
strategies.

The table does not indicate that all listed
channels are currently configured for Twain.

### 19.3. Channel Isolation

Update discovery should identify packages
appropriate to the configured release channel.

Users should not unintentionally receive:

- Experimental development builds.
- Incompatible platform packages.
- Unintended prerelease versions.
- Packages from unrelated distribution streams.

### 19.4. Channel Migration

Moving an installation between release channels
may require additional handling.

Potential considerations include:

- Version ordering.
- Package identity.
- Prerelease version information.
- Configuration compatibility.
- Downgrade behavior.
- User confirmation.

Channel migration should be explicitly validated
before being offered as supported functionality.

---

## 20. Security Considerations

### 20.1. Trusted Distribution

Application installers and updates should be
obtained from trusted Twain distribution sources.

The official repository and release locations
should be documented clearly.

Users should not be encouraged to install
unverified packages obtained from unrelated
distribution sources.

### 20.2. Package Integrity

Application update infrastructure should use
the package integrity mechanisms provided by
the applicable Velopack version.

Integrity verification helps identify damaged
or unexpectedly modified packages.

Package integrity checks should not be confused
with independent verification of publisher identity.

### 20.3. Digital Signing

Digital signing may provide additional assurance
concerning application publisher identity and
package authenticity.

Potential signing considerations include:

- Executable signing.
- Installer signing.
- Native component signing.
- Platform-specific signing requirements.
- Certificate management.
- Timestamping.
- Automated signing infrastructure.

The current signing configuration should be
verified against the applicable release workflow.

This document does not assume that Twain
currently uses a production code-signing certificate.

### 20.4. GitHub Repository Security

The security of the distribution repository
directly affects application update security.

Relevant considerations include:

- Repository access control.
- Account security.
- Multi-factor authentication.
- GitHub Actions permissions.
- Release publishing permissions.
- Workflow dependency security.
- Secret management.
- Protected release branches where applicable.
- Review of unexpected release assets.

### 20.5. Workflow Security

Automated release workflows should avoid
unnecessary privileges.

Workflow security should consider:

- Minimum required token permissions.
- Trusted workflow dependencies.
- Controlled release triggers.
- Validation of release inputs.
- Protection of signing credentials.
- Protection of publishing credentials.
- Avoidance of secret exposure in logs.

### 20.6. Sensitive Information

Application update and packaging infrastructure
must not expose:

- Authentication credentials.
- Private access tokens.
- Signing certificate passwords.
- Private signing keys.
- Sensitive environment variables.
- User profile credentials.
- Private application configuration.

Sensitive values should be managed through
appropriate secret management infrastructure.

### 20.7. Dependency Security

Velopack and associated dependencies should
be reviewed for relevant security advisories.

Security-related dependency upgrades may
justify an off-cycle Twain release.

---

## 21. Error Handling and Diagnostics

### 21.1. Overview

Installation and update failures should provide
sufficient information for investigation and
appropriate user recovery.

### 21.2. Diagnostic Information

Useful diagnostic information may include:

- Installed application version.
- Available update version.
- Update source.
- Update channel.
- Target runtime identifier.
- Operation being performed.
- Operation status.
- Error category.
- Exception information.
- Package download status.
- Application restart status.

Diagnostic information should avoid exposing
authentication credentials or other sensitive
information.

### 21.3. Error Categories

| Error Category | Description |
|----------------|-------------|
| Discovery Error | Available update information could not be retrieved or evaluated. |
| Metadata Error | Required release or package information is invalid or unavailable. |
| Download Error | Required update packages could not be retrieved. |
| Integrity Error | A package failed applicable integrity validation. |
| Installation Error | The application could not be installed successfully. |
| Update Application Error | A downloaded update could not be applied successfully. |
| Restart Error | The updated application could not be restarted successfully. |
| Compatibility Error | The package is incompatible with the current installation or environment. |

These categories provide architectural guidance
and do not necessarily correspond to current
application diagnostic identifiers.

### 21.4. Diagnostic Integration

Update diagnostics should integrate with the
applicable Twain diagnostic infrastructure
where practical.

Velopack-generated logs may also provide
information relevant to installation and
update troubleshooting.

Log locations and availability may depend
on the platform and Velopack version.

### 21.5. User-facing Errors

User-facing update errors should explain:

- Which operation failed.
- Whether the installed application remains usable.
- Whether retrying is appropriate.
- Whether manual installation may be required.
- Where additional diagnostic information is available.

Technical details should be available where
useful without unnecessarily complicating
the primary error message.

---

## 22. Performance and Resource Management

### 22.1. Update Check Performance

Update discovery should avoid unnecessarily
delaying application startup.

Potential considerations include:

- Network request duration.
- GitHub response time.
- Release metadata retrieval.
- Update source availability.
- Repeated update checks.
- Background operation scheduling.

### 22.2. Download Performance

Update download performance may depend on:

- Package size.
- Network bandwidth.
- GitHub distribution availability.
- Full or delta package selection.
- Available disk space.
- Local file system performance.

Download performance should be evaluated
under representative user conditions.

### 22.3. Application Distribution Size

The overall Twain distribution size is
affected by factors including:

- Self-contained .NET runtime files.
- Avalonia dependencies.
- Roslyn dependencies.
- Embedded rendering components.
- Application resources.
- Native libraries.
- Other application dependencies.

Velopack packaging and compression may
reduce distribution download size.

Packaging does not independently eliminate
unnecessary application dependencies.

### 22.4. Distribution Measurements

Relevant measurements may include:

| Measurement | Purpose |
|-------------|---------|
| Published Directory Size | Measures the uncompressed application publish output. |
| Installer Size | Measures the initial installation download. |
| Full Package Size | Measures the complete update package size. |
| Delta Package Size | Measures applicable incremental update download size. |
| Installed Application Size | Measures application disk usage after installation. |
| Update Duration | Measures time required to download and apply an update. |
| Packaging Duration | Measures release package generation time. |

Measurements should identify the applicable
version, platform, architecture, and
publishing configuration.

### 22.5. Separate Performance Workstreams

Published application size optimization
and application performance investigation
are managed through separate development
workstreams.

Distribution changes should not compromise
application functionality solely to reduce
package size.

---

## 23. Cross-platform Distribution

### 23.1. Overview

Velopack provides application packaging and
update capabilities for multiple desktop
operating systems.

The availability of Velopack platform
support does not independently establish
Twain platform compatibility.

### 23.2. Platform Considerations

| Platform | Distribution Considerations |
|----------|-----------------------------|
| Windows | Executable compatibility, installation behavior, signing, WebView2, and Windows-specific dependencies. |
| macOS | Application bundles, architecture compatibility, signing, notarization, and platform-specific dependencies. |
| Linux | Distribution format, executable permissions, native dependencies, and desktop environment integration. |

Actual packaging capabilities depend on
the Velopack version and selected
distribution configuration.

### 23.3. Runtime Identifiers

Separate packages may be required for
different runtime identifiers.

Examples include:

- win-x64
- win-arm64
- osx-x64
- osx-arm64
- linux-x64
- linux-arm64

These identifiers represent potential
.NET deployment targets.

Their inclusion does not indicate that
Twain currently distributes packages
for all listed targets.

### 23.4. Platform Package Isolation

Update infrastructure should prevent
installations from receiving incompatible
operating system or architecture packages.

Release configuration should clearly
distinguish applicable platform packages
and update streams.

### 23.5. Platform Validation

Each supported distribution platform
should be independently validated for:

- Application publishing.
- Package generation.
- Initial installation.
- Application startup.
- Update discovery.
- Update downloading.
- Update application.
- Application restart.
- Configuration preservation.
- Uninstallation.

### 23.6. Cross-platform Migration

Cross-platform target framework migration
remains a separate Twain development
workstream.

Velopack distribution configuration should
be expanded as application-level platform
support becomes available and validated.

---

## 24. Continuous Integration and Release Automation

### 24.1. Overview

GitHub Actions supports automated Twain
build and release operations.

Velopack packaging forms part of the
application distribution process.

### 24.2. Automated Release Workflow

A general automated release workflow
may include:

1. Check out the intended source revision.
2. Establish application version information.
3. Restore NuGet dependencies.
4. Restore required command-line tools.
5. Build the application.
6. Execute automated tests.
7. Publish the desktop application.
8. Retrieve applicable previous release information.
9. Generate Velopack packages.
10. Validate generated release assets.
11. Prepare or update the GitHub release.
12. Upload generated release assets.
13. Review release information.
14. Publish the release.

The authoritative execution order is
maintained in the current GitHub Actions
workflow configuration.

### 24.3. Previous Release Information

Some packaging operations may require
access to previously generated packages.

Previous release information may be
relevant to:

- Delta package generation.
- Release metadata maintenance.
- Update compatibility.
- Version relationship validation.

The absence of previous package information
should be handled according to the
applicable packaging requirements.

### 24.4. Workflow Failures

Release workflow failures may occur during:

- Dependency restoration.
- Application compilation.
- Automated testing.
- Application publishing.
- Tool restoration.
- Velopack packaging.
- Release asset generation.
- GitHub authentication.
- Release creation.
- Asset uploading.

Failed or incomplete workflows should not
be treated as successful release preparation.

### 24.5. Release Publication Control

Automated packaging and release preparation
should remain distinguishable from the
decision to publish a production release.

Production release publication should
follow the applicable Twain release
validation procedure.

### 24.6. Reproducibility

Release automation should support
reproducible packaging from the intended
source revision.

Relevant information includes:

- Source commit.
- Release tag.
- Application version.
- .NET SDK version.
- Velopack library version.
- Velopack tool version.
- Target runtime identifier.
- Publishing configuration.
- Packaging arguments.
- Workflow configuration.

Detailed GitHub Actions configuration
is documented separately.

---

## 25. Release Strategy

### 25.1. Incremental Releases

Twain follows an incremental development
and release strategy.

Frequent releases allow improvements
to be distributed without waiting for
completion of every development workstream.

Velopack supports this strategy by
providing application update infrastructure.

### 25.2. Normal Release Cycles

Normal release cycles may include:

- New functionality.
- Incremental architectural improvements.
- Defect corrections.
- Dependency updates.
- Documentation updates.
- Regression testing.
- Application packaging.
- Release publication.

Development workstreams may continue
across multiple release cycles.

### 25.3. Off-cycle Releases

Off-cycle releases may be appropriate for:

- Critical defects.
- Security corrections.
- Significant application regressions.
- Distribution failures.
- Important compatibility problems.

Off-cycle releases should remain subject
to applicable build, testing, packaging,
and update validation requirements.

### 25.4. Release Readiness

A release should remain functionally usable
even when longer-term development
workstreams are incomplete.

Incomplete functionality should not
unnecessarily compromise established
application behavior.

### 25.5. Historical Release Validation

The Twain 3.0.7 release provided a
successful example of application
update validation.

Validation included:

- Update availability notification.
- Available release notes presentation.
- User-selected upgrade.
- Application installation.
- Application restart.
- Representative article editing operations.
- Profile functionality.
- Find and Replace functionality.
- Skip and Stop operations.
- Custom module functionality.
- General settings.
- Article Alerts.

This validation provides a useful
historical reference for subsequent
release testing.

It does not replace validation of
future releases.

---

## 26. Recovery and Rollback

### 26.1. Overview

Release recovery procedures should address
situations where a published application
version introduces significant problems.

Recovery may require application,
distribution, or source control actions.

### 26.2. Source Control Rollback

Source control rollback may involve:

- Reverting a defective commit.
- Correcting a release branch.
- Restoring a known working implementation.
- Preparing a corrective release.

Source control rollback does not
automatically modify existing application
installations.

### 26.3. Corrective Releases

A corrective release may provide a safer
recovery path than attempting to downgrade
existing installations.

A corrective release should generally
use a newer valid package version.

The corrected application should be
subject to applicable regression testing
and release validation.

### 26.4. Application Downgrades

Installing an older application version
may introduce compatibility concerns.

Potential concerns include:

- Changed configuration formats.
- Changed profile metadata.
- Removed compatibility behavior.
- Changed application data.
- Package version restrictions.
- Update channel behavior.

Automatic downgrade support should not
be assumed to exist.

Downgrade procedures should be explicitly
validated before being documented as
supported recovery operations.

### 26.5. Release Asset Removal

Removing a defective release or its
assets may prevent additional downloads.

However, release removal may also affect:

- Existing installations.
- Update discovery.
- Release metadata.
- Delta package relationships.
- Historical troubleshooting.
- Users attempting manual recovery.

Release asset removal should be treated
as a deliberate distribution decision.

### 26.6. User Data Preservation

Recovery procedures should prioritize
preservation of user configuration
and user-generated data.

Recovery should not unnecessarily require
users to recreate:

- Profiles.
- Preferences.
- Custom modules.
- Find and Replace rules.
- Appearance settings.
- Other saved application configuration.

---

## 27. Upgrade Procedure

Velopack dependencies and packaging tools
should be upgraded incrementally and
independently of unrelated architectural
changes where practical.

### 27.1. Pre-upgrade Review

Before upgrading:

1. Identify the installed Velopack library version.
2. Identify the installed vpk tool version.
3. Review upstream release notes.
4. Review breaking changes.
5. Review application lifecycle changes.
6. Review packaging command changes.
7. Review release metadata changes.
8. Review update compatibility requirements.
9. Review supported platform changes.
10. Review signing requirements.
11. Review applicable security advisories.
12. Review licensing requirements.
13. Establish a known working release baseline.
14. Retain access to a previously installed version.

### 27.2. Dependency Update

1. Update the applicable NuGet package references.
2. Update the packaging tool where required.
3. Ensure library and tool compatibility.
4. Restore dependencies and tools.
5. Review application startup integration.
6. Review update manager integration.
7. Review packaging command arguments.
8. Review automated workflow configuration.
9. Rebuild the Twain solution.
10. Execute the complete automated test suite.

### 27.3. Packaging Validation

After updating Velopack:

1. Publish the application.
2. Generate application packages.
3. Verify package version information.
4. Verify installer generation.
5. Verify required release metadata.
6. Verify full package generation.
7. Verify delta package generation where configured.
8. Review packaging diagnostics.
9. Verify generated release asset completeness.

### 27.4. Installation Validation

Validate the generated installer by:

1. Installing the application in an appropriate
   test environment.
2. Starting the installed application.
3. Verifying application version information.
4. Verifying application configuration.
5. Verifying representative application functionality.
6. Reviewing installation diagnostics.
7. Verifying uninstallation where appropriate.

### 27.5. Update Compatibility Validation

Validate update compatibility by:

1. Establishing an installation of a previous
   supported Twain release.
2. Configuring access to the candidate update
   through an appropriate test distribution source.
3. Checking for available updates.
4. Verifying the offered version.
5. Reviewing available release notes.
6. Downloading the update.
7. Applying the update.
8. Restarting the application.
9. Verifying the installed version.
10. Verifying user configuration preservation.
11. Verifying representative application functionality.

Testing should not unnecessarily expose
unvalidated packages to normal production
update discovery.

### 27.6. Completion

After successful validation:

- Update relevant documentation.
- Update applicable third-party notices.
- Record the dependency upgrade.
- Review release workflow changes.
- Commit dependency changes separately
  where practical.
- Retain the ability to revert the upgrade
  if regressions are identified.

---

## 28. Regression Testing

### 28.1. Automated Testing

Automated tests should validate applicable
application-side update behavior.

Potential test areas include:

| Test Area | Expected Result |
|-----------|-----------------|
| Version comparison | Newer eligible versions are identified correctly. |
| No available update | The application reports that no update is available. |
| Update discovery failure | The failure is distinguished from normal update unavailability. |
| Update information | Available version information is presented correctly. |
| Release notes | Release information corresponds to the applicable version. |
| Update cancellation | Application state remains consistent. |
| Download failure | Appropriate error information is produced. |
| Development execution | Unsupported installation-specific operations are handled appropriately. |
| Update policy | Applicable update eligibility rules are respected. |
| Configuration preservation | Update-related application behavior does not unnecessarily modify user configuration. |

This table describes intended regression
coverage and does not imply that every
listed test is currently implemented.

### 28.2. Integration Testing

Integration testing may be required for:

- Actual Velopack installations.
- GitHub-hosted release discovery.
- Release metadata interpretation.
- Package downloading.
- Update application.
- Application restart.
- Installation compatibility.

Integration tests should use appropriate
test distribution environments where
practical.

### 28.3. Manual Testing

Manual testing remains important because
installation and update behavior involves
application lifecycle and operating system
integration.

Automated unit tests alone cannot establish
complete distribution reliability.

---

## 29. Validation Checklists

### 29.1. Package Preparation

- [ ] The intended source revision is selected.
- [ ] Application version information is correct.
- [ ] The Twain solution builds successfully.
- [ ] All automated tests pass.
- [ ] The application publishes successfully.
- [ ] The published application starts successfully.
- [ ] Required application resources are available.
- [ ] Velopack packaging completes successfully.
- [ ] The installer is generated.
- [ ] Required update packages are generated.
- [ ] Required release metadata is generated.
- [ ] Package version information is correct.
- [ ] Package identity remains compatible.
- [ ] Packaging diagnostics have been reviewed.

### 29.2. GitHub Release Preparation

- [ ] The release tag is correct.
- [ ] The release title is correct.
- [ ] The release version is correct.
- [ ] Release notes are complete.
- [ ] The intended release assets are uploaded.
- [ ] Required update metadata is available.
- [ ] Installer availability is confirmed.
- [ ] Update package availability is confirmed.
- [ ] Prerelease designation is correct.
- [ ] Release channel configuration is correct.
- [ ] Applicable automated workflows completed successfully.

### 29.3. Initial Installation

- [ ] The installer starts successfully.
- [ ] Application installation completes successfully.
- [ ] Twain starts successfully.
- [ ] The installed version is correct.
- [ ] The workspace displays correctly.
- [ ] Application themes operate correctly.
- [ ] Profiles operate correctly.
- [ ] Wiki authentication operates correctly.
- [ ] Article editing operates correctly.
- [ ] Custom module compilation operates correctly.
- [ ] Application preferences operate correctly.
- [ ] Update discovery operates correctly.

### 29.4. Application Update

- [ ] The previous application version starts successfully.
- [ ] The newer version is discovered.
- [ ] The offered update version is correct.
- [ ] Release notes are available where expected.
- [ ] The update can be accepted.
- [ ] Update downloading completes successfully.
- [ ] Update installation completes successfully.
- [ ] Twain restarts successfully.
- [ ] The installed version is correct.
- [ ] Existing profiles are preserved.
- [ ] Existing preferences are preserved.
- [ ] Appearance settings are preserved.
- [ ] Custom module configuration is preserved.
- [ ] Find and Replace configuration is preserved.
- [ ] Article list generation operates correctly.
- [ ] Article content loads correctly.
- [ ] Diff and preview operate correctly.
- [ ] Start operates correctly.
- [ ] Stop operates correctly.
- [ ] Save operates correctly.
- [ ] Skip operates correctly.
- [ ] General Fixes operate correctly.
- [ ] Article Alerts operate correctly.
- [ ] No unrelated functionality has regressed.

### 29.5. Update Failure Handling

- [ ] Unavailable update sources are handled appropriately.
- [ ] Network failures are handled appropriately.
- [ ] Missing release assets are handled appropriately.
- [ ] Invalid update information is handled appropriately.
- [ ] Download failures are reported appropriately.
- [ ] Cancellation is handled appropriately where supported.
- [ ] Existing application functionality remains available
      where recovery is possible.
- [ ] Diagnostic information is sufficient for investigation.

---

## 30. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| No update is discovered. | Incorrect version, update source, release channel, or missing metadata. | Review installed version, published release, and update configuration. |
| Update is not discovered after repository changes. | Outdated repository URL or update source configuration. | Review repository identity and configured update source. |
| A release is visible on GitHub but not offered. | Missing assets, draft status, prerelease filtering, or channel mismatch. | Review release publication status and required metadata. |
| Incorrect version is displayed. | Inconsistent application and package version information. | Review Nerdbank.GitVersioning output and packaging configuration. |
| Release notes are unavailable. | Missing release information or retrieval failure. | Review the corresponding GitHub release and presentation logic. |
| Packaging fails. | Invalid arguments, missing publish output, or incompatible tool version. | Review vpk diagnostics and workflow configuration. |
| Installer is missing. | Packaging failure or incomplete asset upload. | Review generated release output and GitHub assets. |
| Delta package is missing. | Previous package unavailable or incompatible packaging configuration. | Review previous release assets and delta generation requirements. |
| Update download fails. | Network problem, unavailable asset, or insufficient disk space. | Review connectivity, asset availability, and local resources. |
| Update cannot be applied. | Installation state, file access, or package compatibility problem. | Review Velopack logs and installation configuration. |
| Application does not restart. | Startup failure or update lifecycle problem. | Review application diagnostics and installed files. |
| User settings are lost after an update. | Incorrect storage location or configuration migration problem. | Review application data persistence and update behavior. |
| Custom modules fail after an update. | Assembly reference or published dependency problem. | Review Roslyn compilation references and published application files. |
| Editor is unavailable after an update. | Missing resource or embedded rendering initialization failure. | Review Monaco and WebView integration. |
| Update works only in development. | Differences between development and installed application environments. | Validate an actual Velopack-installed application. |
| Update package is unusually large. | Dependency growth or changed publishing configuration. | Compare published output and package sizes against the previous release. |
| Application security warning appears. | Unsigned application or publisher reputation issue. | Review signing status and applicable operating system security requirements. |
| Automated release workflow fails. | Build, packaging, authentication, or asset upload failure. | Review GitHub Actions logs and release workflow configuration. |

Troubleshooting should distinguish application
defects from packaging, installation, update,
repository, and operating system problems.

---

## 31. Known Limitations

Current distribution considerations include:

- Cross-platform application distribution requires
  additional application-level implementation
  and validation.
- Published application size remains an area
  for future investigation.
- Update availability depends on the configured
  distribution source.
- Network availability affects update discovery
  and downloading.
- Development builds may not support installed
  application update operations.
- Delta package availability depends on
  packaging configuration and package relationships.
- Mandatory update policy remains a planned
  application enhancement.
- Installed-version release notes access remains
  a planned application enhancement.
- Application downgrade behavior requires
  explicit compatibility validation.
- Automated testing does not replace actual
  installation and update validation.
- Application signing requirements may vary
  across operating systems.
- Successful update installation does not
  independently guarantee correct application
  behavior.

These considerations should be reviewed as
Twain's distribution infrastructure evolves.

---

## 32. Future Improvements

The following improvements may be considered
during future development cycles.

| ID | Improvement |
|----|-------------|
| VEL-01 | Improve application update diagnostic integration. |
| VEL-02 | Improve update discovery error reporting. |
| VEL-03 | Improve update download progress presentation. |
| VEL-04 | Improve handling of interrupted update downloads. |
| VEL-05 | Improve update preparation during active editing sessions. |
| VEL-06 | Implement access to installed-version release notes. |
| VEL-07 | Establish optional and mandatory update classifications. |
| VEL-08 | Define mandatory update policy and recovery requirements. |
| VEL-09 | Evaluate minimum supported version metadata. |
| VEL-10 | Evaluate additional release channels. |
| VEL-11 | Evaluate controlled prerelease distribution. |
| VEL-12 | Expand automated update regression coverage. |
| VEL-13 | Establish an isolated update integration testing environment. |
| VEL-14 | Improve release asset completeness validation. |
| VEL-15 | Improve package identity and version consistency validation. |
| VEL-16 | Evaluate automated package size reporting. |
| VEL-17 | Evaluate historical distribution size measurements. |
| VEL-18 | Evaluate full and delta package download efficiency. |
| VEL-19 | Evaluate application signing infrastructure. |
| VEL-20 | Improve automated release workflow security validation. |
| VEL-21 | Expand installation and update recovery documentation. |
| VEL-22 | Evaluate update channel migration behavior. |
| VEL-23 | Expand platform-specific packaging as application support develops. |
| VEL-24 | Improve installed application version reporting. |
| VEL-25 | Evaluate automated post-installation smoke testing. |

These identifiers are local documentation
references and do not replace the project's
formal development task register.

Implementation is subject to development
priorities, architectural review, security
requirements, and compatibility requirements.

The following related areas remain separate
development workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Registry and legacy profile migration.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Application notification modernization.
- Application versioning modernization.
- Build and release workflow modernization.

---

## 33. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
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
- [Nerdbank.GitVersioning](Nerdbank.GitVersioning.md)
- [GitHub Actions](GitHubActions.md)

External documentation:

- [Velopack Website](https://velopack.io/)
- [Velopack Documentation](https://docs.velopack.io/)
- [Velopack GitHub Repository](https://github.com/velopack/velopack)
- [Velopack Releases](https://github.com/velopack/velopack/releases)
- [Velopack NuGet Package](https://www.nuget.org/packages/Velopack)
- [Velopack Command-line Tool](https://www.nuget.org/packages/vpk)
- [GitHub Releases Documentation](https://docs.github.com/en/repositories/releasing-projects-on-github)
- [GitHub Actions Documentation](https://docs.github.com/en/actions)
- [.NET Application Publishing](https://learn.microsoft.com/dotnet/core/deploying/)
- [.NET Runtime Identifiers](https://learn.microsoft.com/dotnet/core/rid-catalog)

---

## 34. Document Maintenance

This document should be reviewed whenever
changes materially affect Twain's application
packaging, installation, distribution,
or update infrastructure.

Relevant changes include:

- Velopack dependency upgrades.
- Packaging tool upgrades.
- Application package identity changes.
- Application versioning changes.
- GitHub repository changes.
- Release workflow changes.
- Publishing configuration changes.
- Runtime identifier changes.
- Update source changes.
- Release channel changes.
- Update policy changes.
- Release notes presentation changes.
- Installation behavior changes.
- Application signing changes.
- Platform support changes.
- Distribution security changes.
- Application recovery procedure changes.

The document should distinguish implemented
functionality from proposed or planned
improvements.

Historical distribution information should
be retained where it provides useful
migration, compatibility, or troubleshooting
context.

### 34.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial Velopack development documentation following migration from AWBUpdater, successful incremental release validation, and transition to an independently maintained Twain repository. |
