# Monaco Editor Integration

## Overview

Twain uses Microsoft Monaco Editor as its embedded article editor, providing modern text editing capabilities within the Avalonia desktop application.

The Monaco integration supports:

- Wikitext editing.
- Configurable syntax highlighting.
- Find and Replace.
- Undo and Redo.
- Editor selection and navigation.
- Communication between the embedded editor and the Twain application.

## Dependency Information

| Property | Value |
|---|---|
| Component | Monaco Editor |
| Maintainer | Microsoft |
| Version | 0.56.0 |
| License | MIT |
| Package | `monaco-editor` |
| Source repository | https://github.com/microsoft/monaco-editor |
| Package registry | https://www.npmjs.com/package/monaco-editor |
| Integration | Embedded WebView |
| Runtime distribution | Minified browser assets |

Monaco is maintained as a vendored runtime dependency within the Twain repository.

## Repository Structure

```text
Twain.UI/
    Monaco/
        MonacoEditor.html
        WikitextLanguage.js
        Assets/
            LICENSE
            ThirdPartyNotices.txt
            vs/
                assets/
                basic-languages/
                editor/
                language/
                nls/
                loader.js
                ...
```

### Twain-Specific Files

| File | Purpose |
|---|---|
| `MonacoEditor.html` | Hosts Monaco and provides Twain-specific editor integration. |
| `WikitextLanguage.js` | Provides custom Wikitext language support. |

These files are maintained by the Twain project and must not be overwritten when updating Monaco.

### Third-Party Runtime Assets

The `Assets/vs/` directory contains the Monaco browser runtime distribution, including:

- Editor runtime components.
- JavaScript modules and dynamically loaded chunks.
- Language definitions.
- Language service workers.
- Localization resources.
- Supporting browser assets.

Individual runtime files should not be removed without dependency analysis and comprehensive regression testing.

## Licensing and Attribution

The following files must be preserved with the Monaco runtime distribution:

- `Assets/LICENSE`
- `Assets/ThirdPartyNotices.txt`

These files must accompany Monaco in both the source repository and distributed application.

When updating Monaco, replace these files with the corresponding files supplied by the new upstream distribution.

The Monaco license is separate from the license governing Twain itself.

## Build and Distribution

The Monaco runtime assets are included through the project configurations in:

- `Twain.UI/Twain.UI.csproj`
- `Twain.Desktop/Twain.Desktop.csproj`

The desktop project includes the Monaco directory from Twain.UI and makes its contents available to the running application.

The release packaging process publishes Twain.Desktop and packages the resulting application using Velopack.

The complete downloaded Monaco package is not required for normal compilation or publishing.

## Updating Monaco Editor

Monaco upgrades should be performed as independent dependency updates.

### 1. Prepare the Update

- Identify the intended Monaco version.
- Review upstream release notes and breaking changes.
- Ensure the Git working tree is clean.
- Record the currently installed Monaco version.

### 2. Obtain the Distribution

Download the desired version from the npm package registry.

For example, using npm:

```powershell
npm pack monaco-editor@0.56.0
```

Replace the example version with the intended version.

Extract the downloaded archive into a temporary directory outside the Twain repository.

### 3. Update Runtime Assets

Locate the extracted package's `min/vs/` directory.

Replace the existing contents of:

```text
Twain.UI/Monaco/Assets/vs/
```

with the corresponding runtime distribution from the new package.

Do not merge the new distribution into the existing directory without removing obsolete runtime files. Monaco uses dynamically loaded modules and version-specific filenames that may change between releases.

If the upstream package structure changes, review the integration before proceeding.

### 4. Update Licensing

Copy the new distribution's licensing files into:

```text
Twain.UI/Monaco/Assets/LICENSE
Twain.UI/Monaco/Assets/ThirdPartyNotices.txt
```

Verify that the files correspond to the updated Monaco version.

### 5. Preserve Twain Integration

Do not overwrite:

```text
Twain.UI/Monaco/MonacoEditor.html
Twain.UI/Monaco/WikitextLanguage.js
```

Review these files for compatibility with the new Monaco version and make any necessary changes separately.

### 6. Update Documentation

Update the Monaco version recorded in this document.

Document any integration changes, compatibility issues or significant new capabilities.

### 7. Validate the Update

Perform a clean build, run all automated tests and complete the functional verification described below.

### 8. Commit the Update

Commit the Monaco runtime update independently of unrelated application changes.

Suggested commit summary:

```text
Update Monaco Editor to version X.Y.Z
```

## Regression Testing

The following functionality should be verified after updating Monaco:

- [ ] Solution builds successfully.
- [ ] All automated tests pass.
- [ ] Article editor initializes successfully.
- [ ] Article text loads and displays correctly.
- [ ] Wikitext syntax highlighting works.
- [ ] Editor selection and navigation work.
- [ ] Undo and Redo work.
- [ ] Find and Replace works.
- [ ] Article processing works.
- [ ] Diff and preview functionality work.
- [ ] Article alerts navigate to the expected locations.
- [ ] Custom module functionality remains operational.
- [ ] Application themes display correctly.
- [ ] Release publishing succeeds.
- [ ] Published application initializes the editor successfully.
- [ ] Published application includes Monaco licensing files.
- [ ] No unexpected editor initialization or JavaScript errors occur.

## Repository Hygiene

The following downloaded distribution artifacts must not be committed to the repository root:

```text
/package/
/monaco-editor-*.tgz
```

These paths are excluded through the repository's `.gitignore`.

Only the runtime assets required by Twain, the Twain-specific integration files and the applicable licensing information should be maintained in the active repository.

## Future Improvements

Potential future improvements include:

- Automated Monaco dependency update tooling.
- Runtime asset footprint analysis.
- Automated editor initialization testing.
- Improved JavaScript diagnostic reporting.
- Cross-platform WebView compatibility testing.
- Evaluation of alternative Monaco distribution formats.

Runtime optimization must not compromise editor functionality, language support or licensing compliance.

## Maintenance History

| Date | Twain release cycle | Change |
|---|---|---|
| 2027-01-01 | 3.0.8 | Preserved Monaco license and third-party notices. |
| 2027-01-01 | 3.0.8 | Removed redundant compressed and extracted Monaco distributions. |
| 2027-01-01 | 3.0.8 | Added repository ignore rules for downloaded distributions. |
| 2027-01-01 | 3.0.8 | Established Monaco integration and update documentation. |
