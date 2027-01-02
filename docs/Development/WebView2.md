
# WebView2

## 1. Overview

Twain uses Microsoft Edge WebView2 to provide embedded
web content and web-based application functionality
within its desktop application environment.

WebView2 allows Twain to integrate modern web
technologies with its native Avalonia user interface.

Within Twain, WebView2 supports the infrastructure
associated with:

- Monaco Editor integration.
- Wikitext editing.
- Article preview presentation.
- Article difference presentation.
- HTML rendering.
- JavaScript execution.
- Communication between native and web components.
- Editor command execution.
- Editor selection synchronization.
- Editor state management.
- Embedded application resources.

WebView2 provides an important connection between
Twain's native desktop architecture and its
web-based presentation components.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | Microsoft Edge WebView2 |
| Developer | Microsoft |
| Rendering Engine | Chromium |
| Documentation | https://learn.microsoft.com/microsoft-edge/webview2/ |
| Repository | https://github.com/MicrosoftEdge/WebView2Feedback |
| SDK Distribution | NuGet |
| Runtime Distribution | Microsoft Edge WebView2 Runtime |
| SDK Package | Microsoft.Web.WebView2 |
| Licensing | Microsoft WebView2 licensing terms |
| Twain Target Framework | .NET 10 |
| Current Platform | Windows |
| Related Technology | Monaco Editor |
| Native UI Framework | Avalonia |

### 2.1. Principal Components

| Component | Purpose |
|-----------|---------|
| WebView2 SDK | Provides application integration interfaces. |
| WebView2 Runtime | Provides the underlying browser execution environment. |
| CoreWebView2 | Provides browser functionality and configuration interfaces. |
| CoreWebView2Environment | Represents the browser environment configuration. |
| CoreWebView2Controller | Manages applicable browser hosting and presentation behavior. |
| WebView Host | Integrates embedded browser functionality with the native application. |
| JavaScript Bridge | Supports communication between native and web-based components. |
| User Data Folder | Stores applicable browser environment data. |
| Embedded Resources | Provides locally distributed HTML, JavaScript, CSS, and related resources. |

The authoritative SDK and integration package versions
are maintained in the applicable Twain project files.

### 2.2. SDK and Runtime Distinction

The WebView2 SDK and WebView2 Runtime represent
different components.

The SDK provides development interfaces used by
the application.

The runtime provides the browser execution environment
required by those interfaces.

Updating the SDK does not necessarily update the
installed runtime.

Runtime availability and SDK compatibility should
therefore be evaluated separately.

### 2.3. Avalonia Integration

WebView2 is not the native Avalonia rendering engine.

Twain integrates embedded browser functionality
within its Avalonia application architecture through
the applicable hosting and interoperability components.

The exact hosting implementation and associated
dependencies should be documented from the current
Twain source code.

---

## 3. Licensing

Microsoft Edge WebView2 is distributed under
applicable Microsoft licensing terms.

WebView2 SDK and runtime redistribution requirements
should be reviewed independently.

Relevant considerations include:

- SDK licensing.
- Runtime licensing.
- Runtime redistribution rights.
- Evergreen Runtime distribution.
- Fixed Version Runtime distribution.
- Associated native component licensing.
- Third-party notices.
- Chromium-related licensing information.

The availability of WebView2 through NuGet does not
independently establish unrestricted redistribution
rights for every associated component.

Twain must preserve applicable third-party notices
and comply with the licensing terms associated with
its selected distribution approach.

The use of WebView2 does not change Twain's existing
licensing and historical attribution obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Presentation Infrastructure

The original AutoWikiBrowser application was
implemented using Windows Forms.

Its presentation infrastructure included native
editing controls and historical Windows-specific
web presentation components.

These components reflected the technologies
available during the original application's
development.

### 4.2. Modernization Objectives

Twain's presentation modernization includes
migration toward modern native and embedded
web technologies.

The objectives include:

- Improved article editing functionality.
- Modern HTML rendering.
- Improved article difference presentation.
- Improved article preview presentation.
- Reduced reliance on obsolete browser technologies.
- Improved JavaScript interoperability.
- Improved editor customization.
- Improved accessibility.
- Improved maintainability.
- Separation of presentation and processing logic.

### 4.3. Monaco Editor Integration

Monaco Editor provides a modern web-based
editing environment.

WebView2 provides the Windows browser environment
used to host applicable Monaco Editor functionality
within Twain.

The responsibilities of Monaco Editor and WebView2
should remain distinct.

Monaco Editor provides editing functionality.

WebView2 provides the embedded browser environment
in which that functionality executes.

### 4.4. Cross-platform Modernization

Twain's migration to Avalonia establishes a
foundation for cross-platform desktop support.

However, Microsoft Edge WebView2 remains a
Windows-specific embedded browser technology.

The use of Avalonia does not independently make
WebView2 functionality available on macOS or Linux.

Cross-platform embedded browser support remains
an important future architectural consideration.

---

## 5. Twain Architecture

### 5.1. Component Responsibilities

| Component | Responsibility |
|-----------|----------------|
| Twain.Desktop | Application hosting and applicable platform initialization. |
| Twain.UI | Native presentation, embedded browser hosting, and user interaction. |
| Twain.Core | Article processing, editing state, wiki communication, and shared application functionality. |
| Twain.Diagnostics | Applicable browser initialization and interoperability diagnostics. |
| Twain.Tests | Automated validation of application-side presentation and interoperability logic. |
| Avalonia | Native desktop user interface infrastructure. |
| WebView2 | Embedded Windows browser execution environment. |
| Monaco Editor | Web-based article editing functionality. |
| JavaScript Bridge | Communication between native application components and embedded web components. |

This table describes architectural responsibilities
rather than an exhaustive inventory of current
implementation locations.

### 5.2. Presentation Architecture

The conceptual presentation architecture is:

```mermaid
flowchart TD
    A[Twain.Desktop]
    B[Twain.UI]
    C[Avalonia Workspace]
    D[Embedded Browser Host]
    E[WebView2 Runtime]
    F[Monaco Editor]
    G[Article Preview]
    H[Article Diff]
    I[JavaScript Bridge]
    J[Twain.Core]
    K[Article Editing Session]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
    E --> G
    E --> H
    F <--> I
    I <--> B
    B <--> J
    J <--> K
```

This diagram represents the conceptual architecture.

It does not imply that the editor, preview, and
difference presentation necessarily share the same
WebView2 instance or hosting implementation.

### 5.3. Separation of Responsibilities

Embedded browser components should remain focused
on presentation and interaction.

Core application responsibilities should remain
outside the browser environment where practical.

These responsibilities include:

- Wiki authentication.
- MediaWiki API communication.
- Article processing.
- General Fixes.
- Find and Replace processing.
- Article Alerts.
- Custom module execution.
- Redirect resolution.
- Wikilink analysis.
- Profile management.
- Application preferences.
- Article saving.

The browser environment should not become the
authoritative implementation of core article
processing functionality.

### 5.4. Browser Independence

Application-level editing and presentation
interfaces should avoid unnecessary dependencies
on WebView2-specific types.

This separation will support:

- Improved automated testing.
- Reduced platform coupling.
- Alternative embedded browser implementations.
- Future macOS support.
- Future Linux support.
- Improved presentation component maintainability.

---

## 6. WebView2 Runtime

### 6.1. Overview

The WebView2 Runtime provides the browser
execution environment required by WebView2
applications.

Runtime availability must be distinguished from
the availability of the Microsoft Edge browser.

An installed Microsoft Edge browser should not
automatically be treated as proof that every
required WebView2 Runtime configuration is available.

### 6.2. Runtime Distribution Models

Microsoft provides different WebView2 Runtime
distribution approaches.

| Distribution Model | Description |
|--------------------|-------------|
| Evergreen Runtime | A shared runtime maintained through Microsoft's runtime update infrastructure. |
| Fixed Version Runtime | A specific runtime version distributed and maintained with the application. |

### 6.3. Evergreen Runtime

The Evergreen Runtime provides a browser environment
that can receive updates independently of Twain.

Potential advantages include:

- Reduced application distribution size.
- Shared runtime installation.
- Automatic runtime security updates.
- Reduced application-specific runtime maintenance.

Potential considerations include:

- Runtime availability.
- Runtime version differences between users.
- Runtime behavior changes following updates.
- Enterprise update restrictions.
- Offline installation requirements.

### 6.4. Fixed Version Runtime

The Fixed Version Runtime allows an application
to use a specifically selected browser runtime.

Potential advantages include:

- Greater runtime version consistency.
- Controlled runtime upgrade timing.
- Improved environment reproducibility.

Potential disadvantages include:

- Increased application distribution size.
- Additional security maintenance responsibilities.
- Additional packaging requirements.
- Additional runtime compatibility validation.

### 6.5. Twain Runtime Configuration

The current Twain runtime distribution approach
should be verified against:

- Application project configuration.
- WebView initialization logic.
- Published application files.
- Velopack packaging configuration.
- Installation requirements.
- Release workflows.

This document does not assume that Twain bundles
a Fixed Version Runtime.

### 6.6. Runtime Availability

Application initialization should account for
situations where:

- The required runtime is unavailable.
- Runtime initialization fails.
- The installed runtime is incompatible.
- Runtime files cannot be accessed.
- Browser process initialization fails.
- Runtime installation is restricted.

Runtime-related failures should provide useful
diagnostic information and appropriate user guidance.

---

## 7. Browser Initialization

### 7.1. Overview

Embedded browser initialization establishes
the environment required for rendering and
JavaScript execution.

Initialization may occur asynchronously.

Application components should not assume that
browser functionality is immediately available
when a native control is created.

### 7.2. Initialization States

Potential initialization states include:

| State | Description |
|-------|-------------|
| Not Initialized | Browser initialization has not started. |
| Initializing | Browser environment initialization is in progress. |
| Ready | Browser infrastructure is available. |
| Content Loading | Required web content is being loaded. |
| Content Ready | The hosted content is ready for interaction. |
| Failed | Initialization or content loading failed. |
| Disposed | Browser resources have been released. |

These states represent architectural guidance
rather than verified current Twain state identifiers.

### 7.3. Browser Readiness

Browser readiness and editor readiness represent
different conditions.

A successfully initialized WebView2 environment
does not necessarily indicate that Monaco Editor
has completed initialization.

Application commands should account for:

- Browser environment readiness.
- Browser control readiness.
- HTML document loading.
- JavaScript initialization.
- Monaco Editor initialization.
- JavaScript bridge availability.
- Article document availability.

### 7.4. Initialization Workflow

The conceptual initialization workflow is:

```mermaid
flowchart TD
    A[Create Native Host]
    B[Initialize Browser Environment]
    C{Initialization Successful?}
    D[Report Initialization Failure]
    E[Configure Browser]
    F[Register Message Handlers]
    G[Load Local Web Resources]
    H[Initialize Hosted Components]
    I[Receive Readiness Notification]
    J[Enable Application Commands]

    A --> B
    B --> C
    C -->|No| D
    C -->|Yes| E
    E --> F
    F --> G
    G --> H
    H --> I
    I --> J
```

### 7.5. Initialization Failures

Initialization failures should distinguish between:

- Runtime availability failures.
- Browser environment creation failures.
- Native hosting failures.
- Resource loading failures.
- JavaScript initialization failures.
- Monaco Editor initialization failures.
- Interoperability failures.

An initialization failure should not be reported
merely as an empty article document.

---

## 8. Embedded Web Resources

### 8.1. Overview

Twain uses web-based resources to support
embedded presentation functionality.

Relevant resources may include:

- HTML documents.
- JavaScript files.
- CSS stylesheets.
- Monaco Editor resources.
- Editor configuration.
- Syntax highlighting definitions.
- Browser interoperability scripts.
- Images and icons.
- Preview templates.
- Difference presentation templates.

### 8.2. Local Resource Distribution

Application-critical web resources should
generally be distributed with the application.

Local resource distribution provides:

- Reduced external service dependencies.
- Improved startup reliability.
- Improved version consistency.
- Improved offline availability.
- Reduced exposure to unexpected external changes.
- Improved release reproducibility.

### 8.3. External Resource Dependencies

External web resources should not be required
for essential local editing functionality
without an explicit architectural reason.

Potential external dependency problems include:

- Network unavailability.
- Content delivery network failures.
- Unexpected resource updates.
- External service restrictions.
- Security vulnerabilities.
- Resource version incompatibility.

### 8.4. Resource Loading Approaches

WebView2 supports multiple approaches to
loading application resources.

Potential approaches include:

- Local file navigation.
- HTML string navigation.
- Virtual host name mapping.
- Application-controlled resource responses.

The selected approach should consider:

- Resource origin behavior.
- Relative resource references.
- Browser security restrictions.
- JavaScript module loading.
- Resource access permissions.
- Application packaging compatibility.

### 8.5. Resource Version Consistency

Embedded resources should remain compatible
with the corresponding native application
implementation.

A JavaScript resource from one application
version should not be assumed compatible
with a native interoperability implementation
from another version.

Resource changes should be included in
normal release validation.

---

## 9. Native and JavaScript Communication

### 9.1. Overview

WebView2 provides mechanisms for communication
between native application code and hosted
JavaScript components.

This communication allows Twain to coordinate
native application functionality with web-based
editor and presentation behavior.

### 9.2. Communication Directions

| Direction | Example |
|-----------|---------|
| Native to JavaScript | Request that the editor load article content. |
| JavaScript to Native | Notify Twain that article content has changed. |
| Native to JavaScript | Execute an editor command. |
| JavaScript to Native | Report the current editor selection. |
| Native to JavaScript | Apply editor appearance settings. |
| JavaScript to Native | Report editor initialization completion. |

### 9.3. Native JavaScript Execution

WebView2 provides JavaScript execution
capabilities through interfaces such as
ExecuteScriptAsync.

An illustrative example is:

```csharp
string result = await coreWebView2.ExecuteScriptAsync(
    "document.title");
```

This example demonstrates the general WebView2
API concept.

It does not represent the current Twain
interoperability implementation.

JavaScript execution should use controlled
commands and appropriately serialized arguments.

### 9.4. JavaScript Message Posting

Hosted JavaScript may communicate with the
native application through WebView2 messaging.

An illustrative example is:

```javascript
window.chrome.webview.postMessage({
    type: "editorReady"
});
```

Native application components may receive
these messages through WebMessageReceived.

The exact Twain message names and payload
structures should be documented from the
current interoperability implementation.

### 9.5. Structured Messages

Structured messages should be preferred
over ambiguous command strings.

An illustrative message format is:

```json
{
  "type": "editorContentChanged",
  "requestId": "example-request",
  "payload": {
    "documentVersion": 12
  }
}
```

Potential message properties include:

- Message type.
- Request identifier.
- Document identifier.
- Document version.
- Payload.
- Success status.
- Error information.
- Protocol version.

These properties represent proposed
interoperability conventions.

They do not establish a currently implemented
Twain messaging protocol.

### 9.6. Message Validation

Native message handlers should validate:

- Message origin.
- Message type.
- Expected payload structure.
- Required properties.
- Applicable value ranges.
- Current document identity.
- Current application state.
- Authorization for the requested operation.

Unexpected messages should not automatically
result in native application command execution.

### 9.7. Message Serialization

Application data transferred between native
and JavaScript components should use
appropriate serialization.

Article text must not be inserted directly
into executable JavaScript without appropriate
escaping or serialization.

Relevant content may contain:

- Quotation marks.
- Backslashes.
- Newline characters.
- Unicode characters.
- HTML markup.
- JavaScript-like text.
- Wikitext templates.
- Embedded code examples.

Serialization should preserve the original
article content without introducing
unintended script execution.

---

## 10. Article Editing Integration

### 10.1. Overview

WebView2 provides the browser environment
used by applicable Monaco Editor functionality.

The article editor must remain synchronized
with the authoritative Twain editing session.

### 10.2. Editing Responsibilities

| Component | Responsibility |
|-----------|----------------|
| Article Editing Session | Maintains applicable article editing state. |
| Twain.Core | Performs core article processing and transformation. |
| Twain.UI | Coordinates user interaction and editing commands. |
| Monaco Editor | Provides interactive document editing functionality. |
| WebView2 | Hosts the editor and supports native interoperability. |

### 10.3. Document Loading

Article document loading should account for:

- Article identity.
- Original article content.
- Processed article content.
- Current document content.
- Editor initialization state.
- Selection state.
- Undo and redo history.
- Applicable read-only state.

Document loading should not unintentionally
associate article content with the wrong
article editing session.

### 10.4. Document Synchronization

Document synchronization should maintain
consistency between:

- Native editing session content.
- Browser-hosted editor content.
- Processed article content.
- Difference presentation.
- Preview presentation.
- Save operation content.

Synchronization should avoid unnecessary
replacement of the complete editor document
when smaller updates are sufficient.

### 10.5. Stale Document Messages

Asynchronous browser messages may arrive
after the application has changed articles
or editing sessions.

Messages associated with an obsolete
document should not modify the current
article.

Potential safeguards include:

- Document identifiers.
- Session identifiers.
- Document version numbers.
- Request correlation identifiers.
- Cancellation.
- Explicit state validation.

### 10.6. Feedback Loop Prevention

Native document updates may trigger
browser-side content change notifications.

Browser-side changes may then trigger
additional native document updates.

Interoperability should avoid unintended
feedback loops that cause:

- Repeated document replacement.
- Duplicate change notifications.
- Excessive JavaScript execution.
- Selection loss.
- Undo history corruption.
- Increased processing latency.

### 10.7. Save Operation Safety

The content submitted to MediaWiki should
represent the intended current article
document.

Save operations should not rely on stale
browser content or an outdated native
document snapshot.

---

## 11. Editor Commands

### 11.1. Overview

Native application commands may need to
invoke functionality within the hosted
editor.

Potential editor commands include:

- Undo.
- Redo.
- Cut.
- Copy.
- Paste.
- Select All.
- Find.
- Replace.
- Navigate to position.
- Navigate to line.
- Comment selected text.
- Delink selected wikilink.
- Apply text transformations.
- Restore editor focus.

### 11.2. Command Routing

Command routing should distinguish between:

- Native application commands.
- Browser-hosted editor commands.
- Workspace commands.
- Article processing commands.
- Operating system commands.

Commands should be routed according to
the current application context and
keyboard focus.

### 11.3. Undo and Redo

Undo and redo operations should preserve
the expected editor history.

Native and browser-side command handling
should not independently maintain
conflicting undo histories.

Twain has previously validated Undo and
Redo integration through its WebView2
message handling infrastructure.

Additional regression testing should
consider grouped operations and changes
introduced by application-level processing.

### 11.4. Command Availability

Commands should account for:

- Browser initialization state.
- Editor initialization state.
- Current document availability.
- Read-only state.
- Current selection.
- Undo history availability.
- Redo history availability.
- Active processing operations.

Unavailable commands should not generate
unnecessary browser execution failures.

### 11.5. Command Completion

Where appropriate, browser-side commands
should provide sufficient completion
information to determine whether:

- The command was accepted.
- The command completed.
- The document changed.
- The selection changed.
- An error occurred.

---

## 12. Editor Selection and Navigation

### 12.1. Overview

Editor selection information is important
for coordinating native application
functionality with the hosted editor.

Relevant functionality includes:

- Find and Replace.
- Article Alerts.
- Wikilink analysis.
- Redirect analysis.
- Delinking.
- Text transformations.
- Context menu operations.
- Navigation to article sections.

### 12.2. Position Representation

Different components may represent
document positions differently.

| Representation | Description |
|----------------|-------------|
| Character Offset | Position within the complete document text. |
| Line Number | Position identified by document line. |
| Column Number | Position within a document line. |
| Selection Range | Start and end positions of selected content. |
| Text Span | Offset and length within a document. |

Position conversion should be centralized
where practical.

### 12.3. Position Conversion

Position conversion should account for:

- Zero-based and one-based indexing.
- Windows and Unix line endings.
- Unicode surrogate pairs.
- Combining characters.
- Empty lines.
- End-of-document positions.
- Multiline selections.
- Document modifications.

Monaco Editor and .NET strings commonly
use UTF-16 code-unit positions.

However, indexing conventions and newline
normalization still require careful
coordination.

### 12.4. Selection Synchronization

Selection synchronization should preserve
the intended selection when:

- Navigating to an Article Alert.
- Selecting a wikilink occurrence.
- Navigating to a redirect.
- Applying a text transformation.
- Returning from a dialog.
- Restoring editor focus.

### 12.5. Document Modification

Previously calculated document positions
may become invalid after article content
has changed.

Navigation requests should account for
the document version associated with
the original analysis result.

---

## 13. Article Preview

### 13.1. Overview

Article preview functionality allows
users to inspect the rendered
representation of article content.

Embedded browser infrastructure provides
a suitable environment for displaying
HTML-based preview information.

### 13.2. Preview Responsibilities

Preview functionality should distinguish
between:

- Current wikitext content.
- MediaWiki-generated rendering.
- Preview HTML.
- Browser presentation.
- External resources.
- User navigation.

WebView2 provides rendering infrastructure.

It does not independently implement
MediaWiki's wikitext parser.

### 13.3. Preview Generation

Preview content may depend on:

- Current article text.
- Current wiki configuration.
- Page title.
- Namespace.
- Templates.
- Parser functions.
- MediaWiki extensions.
- Site-specific styles.
- External resources.

Preview generation should use the
appropriate application and MediaWiki
infrastructure.

### 13.4. Preview Refresh

Preview refresh behavior should avoid:

- Displaying content from an obsolete article.
- Repeated unnecessary network requests.
- Unnecessary browser reinitialization.
- Blocking native application interaction.
- Applying outdated asynchronous results.

### 13.5. Preview Security

Rendered wiki content should be treated
as externally supplied content.

Preview content should not automatically
receive access to privileged native
application functionality.

Preview navigation and resource loading
should be governed by an appropriate
security policy.

---

## 14. Article Difference Presentation

### 14.1. Overview

Article difference presentation allows
users to review changes before saving
article modifications.

WebView2 supports the rendering of
HTML-based difference information.

### 14.2. Difference Responsibilities

Difference functionality should distinguish
between:

- Original article content.
- Modified article content.
- Difference calculation.
- Difference HTML generation.
- Browser rendering.
- User navigation.

The browser should not become the
authoritative source of article
difference calculations unless explicitly
required by the selected architecture.

### 14.3. Difference Presentation

Difference presentation should support:

- Added content.
- Removed content.
- Modified content.
- Contextual information.
- Readable formatting.
- Appropriate line wrapping.
- Theme compatibility.
- Accessible visual distinctions.

### 14.4. Accessibility

Difference presentation should not rely
exclusively on red and green color
distinctions.

Additional indicators may include:

- Addition and removal symbols.
- Text labels.
- Distinct backgrounds.
- Borders.
- Typography.
- Accessible descriptions.

### 14.5. Difference Consistency

The displayed difference should correspond
to the current article editing session.

A stale difference should not be
presented as an accurate representation
of the content currently being saved.

### 14.6. Large Article Differences

Large differences may introduce
performance and usability concerns.

Potential considerations include:

- HTML document size.
- Browser rendering duration.
- Memory consumption.
- Scrolling responsiveness.
- Line wrapping.
- Difference calculation duration.
- Repeated presentation refreshes.

---

## 15. HTML Rendering

### 15.1. Overview

WebView2 provides modern Chromium-based
HTML rendering capabilities.

Relevant web technologies include:

- HTML.
- CSS.
- JavaScript.
- DOM manipulation.
- Unicode text rendering.
- Web accessibility infrastructure.
- Browser layout and scrolling.

### 15.2. HTML Content Generation

Application-generated HTML should use
appropriate encoding and serialization.

Wikitext and externally supplied content
must not be treated as trusted HTML
solely because it is displayed within
the desktop application.

### 15.3. Styling

Embedded presentation styling should
remain consistent with the applicable
Twain theme.

Styling considerations include:

- Background colors.
- Foreground colors.
- Font family.
- Font size.
- Line spacing.
- Selection appearance.
- Difference indicators.
- Scrollbar appearance.
- Link appearance.

### 15.4. Resource Loading

HTML content may reference additional
resources.

Resource loading should distinguish between:

- Trusted local application resources.
- MediaWiki-provided resources.
- External website resources.
- User-provided content.
- Unexpected navigation requests.

### 15.5. Rendering Failures

Rendering failures may occur because of:

- Invalid HTML.
- Missing resources.
- JavaScript errors.
- Browser process failures.
- Resource access restrictions.
- Unsupported configuration.
- Incorrect document initialization.

Rendering failures should provide
diagnostic information where practical.

---

## 16. Themes and Appearance

### 16.1. Overview

Twain supports application appearance
customization through its native
theme infrastructure.

Embedded browser components should
remain visually coordinated with
the native application.

### 16.2. Theme Integration

The intended Twain theme set includes:

| Theme | Description |
|-------|-------------|
| Legacy | Modernized appearance inspired by the historical AutoWikiBrowser interface. |
| Modern Light | Contemporary light application appearance. |
| Modern Dark | Contemporary dark application appearance. |

Historical or transitional themes may
remain available during modernization.

### 16.3. Browser Theme Synchronization

Theme changes may require updates to:

- Monaco Editor themes.
- Preview stylesheets.
- Difference stylesheets.
- Browser backgrounds.
- Scrollbars.
- Context menus.
- Selection colors.
- Focus indicators.

### 16.4. Dynamic Theme Changes

Theme changes should avoid unnecessary:

- Browser environment recreation.
- Article document replacement.
- Editor selection loss.
- Undo history loss.
- Workspace disruption.
- Application restart requirements.

### 16.5. Theme Persistence

Embedded browser appearance should
derive from the authoritative Twain
appearance configuration.

Browser components should not independently
maintain conflicting application theme
preferences.

### 16.6. Contrast and Readability

Theme validation should consider:

- Text contrast.
- Selection visibility.
- Difference readability.
- Link visibility.
- Focus indicators.
- Disabled control appearance.
- High contrast requirements.

---

## 17. Keyboard Input and Focus

### 17.1. Overview

Embedded browser controls participate
in application keyboard and focus
management.

Native and browser-based controls may
have different input handling behavior.

### 17.2. Keyboard Shortcut Conflicts

Potential shortcut conflicts include:

- Native application shortcuts.
- Monaco Editor shortcuts.
- Browser shortcuts.
- Operating system shortcuts.
- Workspace navigation shortcuts.
- Context-specific commands.

Shortcut behavior should be documented
in the Twain Keyboard Shortcut Map.

### 17.3. Focus Management

Focus management should account for:

- Article loading.
- Start operations.
- Stop operations.
- Save operations.
- Skip operations.
- Dialog opening.
- Dialog closing.
- Workspace pane changes.
- Editor navigation.
- Context menu interaction.

### 17.4. Focus Restoration

Returning from an application dialog
should restore focus to the appropriate
component where practical.

Focus restoration should not unexpectedly
modify the current editor selection.

### 17.5. Browser Accelerator Keys

WebView2 provides configuration and
event handling associated with browser
accelerator keys.

Browser-level shortcuts should be
reviewed for conflicts with intended
Twain application commands.

Disabling browser accelerator keys
should not unintentionally remove
required editor functionality.

### 17.6. Clipboard Operations

Clipboard functionality may involve
both native application and browser
infrastructure.

Relevant operations include:

- Copy.
- Cut.
- Paste.
- Copy selected article text.
- Copy wikilink information.
- Copy diagnostic information.

Clipboard access should respect the
applicable platform security model
and user interaction requirements.

---

## 18. Context Menus

### 18.1. Overview

Embedded browser components may provide
default browser context menus.

Twain also provides application-specific
context menu functionality.

### 18.2. Context Menu Responsibilities

Application context menus should
present actions relevant to the
current editing context.

Potential actions include:

- Undo.
- Redo.
- Cut.
- Copy.
- Paste.
- Select All.
- Preparse.
- Comment selected text.
- Delink selected wikilink.
- Unicodify page.
- Fix excess whitespace.
- Navigate to applicable wiki content.

### 18.3. Default Browser Context Menus

Default browser context menus may
contain actions that are unnecessary
or inappropriate within Twain.

Examples may include:

- Browser navigation.
- Page inspection.
- Printing.
- Saving web pages.
- Opening browser-specific interfaces.

The application should explicitly
determine which browser context menu
capabilities are appropriate.

### 18.4. Context Menu State

Context menu availability should
account for:

- Current editor selection.
- Current document.
- Read-only state.
- Browser readiness.
- Active processing state.
- Applicable command availability.

### 18.5. Selection Preservation

Opening and closing a context menu
should not unintentionally discard
the selection associated with the
requested operation.

---

## 19. Navigation Management

### 19.1. Overview

WebView2 supports browser navigation
within the embedded environment.

Twain should distinguish embedded
application navigation from external
website navigation.

### 19.2. Navigation Categories

| Category | Description |
|----------|-------------|
| Local Application Navigation | Navigation to trusted application-controlled resources. |
| Wiki Navigation | Navigation associated with MediaWiki content. |
| External Navigation | Navigation to unrelated external websites. |
| Unexpected Navigation | Navigation not associated with an approved application operation. |

### 19.3. Navigation Policy

Navigation policy should consider:

- Destination URI.
- URI scheme.
- Destination origin.
- User initiation.
- Current browser purpose.
- External resource requirements.
- Security restrictions.

Unexpected navigation should not
replace essential application-hosted
editor content.

### 19.4. External Links

External links may be opened using
the appropriate operating system
browser infrastructure.

The application should distinguish
external link handling from internal
editor and preview navigation.

### 19.5. New Window Requests

Embedded browser content may request
new windows.

New window requests should be
evaluated according to the applicable
application navigation policy.

Unexpected requests should not
automatically create unrestricted
browser windows.

### 19.6. Downloads

Browser-initiated downloads should
be controlled according to the
purpose of the embedded browser
component.

Application editing components should
not provide unrestricted browser
download functionality without an
explicit requirement.

---

## 20. Security Architecture

### 20.1. Overview

WebView2 introduces an embedded
browser execution environment into
the native application.

Browser content and native application
functionality represent different
security boundaries.

### 20.2. Trust Boundaries

| Content or Component | General Trust Consideration |
|----------------------|-----------------------------|
| Native Application Code | Trusted application implementation. |
| Packaged Editor Resources | Application-controlled resources. |
| Wiki Article Content | Externally supplied content. |
| Rendered Wiki HTML | Externally supplied presentation content. |
| External Websites | Untrusted external content. |
| JavaScript Messages | Input requiring validation. |
| Native Host Interfaces | Privileged functionality requiring protection. |

### 20.3. Trusted Editor Origins

Application-controlled editor resources
should be loaded from a predictable
and appropriately restricted origin.

Privileged message handlers should
validate that requests originate
from an expected source.

### 20.4. Untrusted Wiki Content

Wiki content may contain:

- HTML markup.
- External links.
- Embedded media.
- Code examples.
- Unexpected character sequences.
- Malformed markup.
- Content intended to influence rendering.

Wiki content must not be granted
native application privileges merely
because it is displayed within Twain.

### 20.5. Script Injection Prevention

Application-generated JavaScript should
avoid directly interpolating untrusted
article text into executable code.

Structured serialization should be
used where practical.

HTML generation should apply appropriate
encoding or sanitization according
to the intended rendering context.

### 20.6. Native Host Objects

WebView2 supports mechanisms for
exposing native functionality to
hosted web content.

Native host object exposure should
be avoided unless explicitly required.

Where native objects are exposed,
their accessible functionality should
be restricted to the minimum required
operations.

### 20.7. Browser Permissions

Browser permission requests should
be evaluated according to the
purpose of the embedded component.

Permissions requiring particular
attention include:

- Camera.
- Microphone.
- Geolocation.
- Notifications.
- Clipboard access.
- File system access.

Permissions unrelated to the
embedded component's purpose should
not be granted automatically.

### 20.8. Developer Tools

Browser developer tools are useful
during application development.

Production availability should be
an explicit application decision.

Disabling developer tools does not
replace appropriate browser security
and trust boundary enforcement.

### 20.9. Browser Security Updates

The WebView2 Runtime should remain
appropriately maintained.

Runtime security considerations depend
on the selected distribution model.

Fixed Version Runtime distribution
requires particular attention to
application-managed security updates.

### 20.10. Certificate Errors

Certificate validation failures
should not be bypassed automatically.

Network certificate errors should
be reported and handled according
to an appropriate application
security policy.

---

## 21. Authentication and Sensitive Information

### 21.1. Overview

Twain's wiki authentication infrastructure
should remain distinct from its
embedded browser presentation infrastructure.

### 21.2. MediaWiki Authentication

MediaWiki authentication may involve:

- User credentials.
- Authentication tokens.
- Session cookies.
- CSRF tokens.
- Site-specific permissions.
- Global account information.
- CAPTCHA challenges.

These values should be managed
through the appropriate application
authentication infrastructure.

### 21.3. Browser Credential Isolation

Browser-hosted editor and presentation
components should not receive wiki
credentials unless explicitly required
by an approved authentication design.

The JavaScript bridge should not
unnecessarily expose:

- Passwords.
- Authentication tokens.
- CSRF tokens.
- Credential store contents.
- Private profile information.
- GitHub access tokens.
- Sensitive application configuration.

### 21.4. Browser and API Sessions

A WebView2 browser session and
a native MediaWiki API session
represent separate execution contexts.

Browser cookies should not automatically
be assumed equivalent to the
authentication state maintained by
Twain's API infrastructure.

### 21.5. CAPTCHA Integration

Embedded browser functionality may
be relevant to certain CAPTCHA
verification approaches.

Potential providers include:

- SimpleCaptcha.
- FancyCaptcha.
- QuestyCaptcha.
- hCaptcha.
- Turnstile.

These providers have different
verification requirements.

Not every CAPTCHA provider requires
an embedded browser.

Browser-based CAPTCHA integration
must follow the applicable MediaWiki
and CAPTCHA provider requirements.

The presence of WebView2 does not
independently establish compatibility
with a particular CAPTCHA provider.

CAPTCHA implementation remains a
separate Twain development workstream.

### 21.6. Sensitive Diagnostic Information

Browser diagnostics must not
unnecessarily record:

- Authentication credentials.
- Session cookies.
- Authentication tokens.
- CAPTCHA response tokens.
- Private profile information.
- Sensitive article content.
- Private application configuration.

---

## 22. Browser User Data

### 22.1. Overview

WebView2 uses browser user data
storage for applicable runtime
and browser state.

Browser data may include:

- Cache files.
- Cookies.
- Local storage.
- IndexedDB data.
- Browser preferences.
- Runtime configuration.
- Temporary resources.

### 22.2. User Data Folder

The WebView2 user data folder
should be located in an appropriate
application-accessible directory.

Location selection should consider:

- User permissions.
- Application installation location.
- Application updates.
- Multiple application instances.
- Browser environment sharing.
- Data persistence.
- Disk usage.
- Troubleshooting requirements.

### 22.3. Application Data Separation

Browser-generated data should remain
distinguishable from authoritative
Twain application configuration.

Browser storage should not replace
the appropriate application stores
for:

- Saved profiles.
- Application preferences.
- Appearance settings.
- Find and Replace rules.
- Custom module configuration.
- Workspace configuration.

### 22.4. Cache Management

Browser cache management should
balance:

- Startup performance.
- Resource loading performance.
- Disk consumption.
- Resource version consistency.
- Troubleshooting requirements.
- User data preservation.

Cache deletion should not be
performed indiscriminately during
normal application startup.

### 22.5. Data Isolation

Where different browser components
require different trust boundaries,
browser environment or profile
isolation should be evaluated.

Potential examples include:

- Trusted local editor content.
- Externally supplied preview content.
- Browser-based authentication.
- Browser-based CAPTCHA verification.

The appropriate isolation approach
should be determined through
architectural and security review.

### 22.6. Uninstallation

Browser user data retention and
removal behavior should be documented
as part of application installation
and uninstallation procedures.

Application uninstallation should not
be assumed to remove every browser
data directory automatically.

---

## 23. Threading and Asynchronous Operations

### 23.1. Overview

WebView2 initialization, navigation,
and JavaScript execution may involve
asynchronous operations.

Browser hosting also introduces
native UI thread requirements.

### 23.2. UI Thread Requirements

WebView2 components should be
accessed according to their
threading requirements.

Native application code should
coordinate browser operations with
the applicable Avalonia dispatcher
and UI thread infrastructure.

### 23.3. Asynchronous Execution

Asynchronous browser operations
should avoid blocking the native
application UI thread.

Blocking operations may cause:

- Unresponsive application windows.
- Delayed editor interaction.
- Delayed browser initialization.
- Deadlocks.
- Delayed message processing.
- Application shutdown problems.

### 23.4. Cancellation

Application operations associated
with browser functionality should
support cancellation where practical.

Relevant scenarios include:

- Article changes.
- Preview refreshes.
- Difference refreshes.
- Application shutdown.
- Workspace pane disposal.
- Superseded editor requests.

Not every underlying browser operation
supports direct cancellation.

Application-level cancellation may
therefore require ignoring obsolete
results.

### 23.5. Operation Ordering

Asynchronous operations may complete
in a different order from their
initiation order.

Application components should avoid
assuming that the most recently
completed operation represents the
most recently requested operation.

### 23.6. Exception Handling

Exceptions associated with asynchronous
browser operations should be observed
and handled appropriately.

Fire-and-forget operations should
not silently conceal initialization,
navigation, or interoperability failures.

---

## 24. Lifecycle and Resource Management

### 24.1. Overview

Embedded browser components may
maintain significant native and
managed resources.

Resource management is important
for application stability and
performance.

### 24.2. Browser Lifecycle

Relevant lifecycle stages include:

- Environment creation.
- Browser initialization.
- Content loading.
- Normal operation.
- Content replacement.
- Browser process failure.
- Workspace removal.
- Resource disposal.
- Application shutdown.

### 24.3. Event Handler Management

Browser event handlers should be
registered and removed appropriately.

Repeated initialization should not
introduce duplicate event subscriptions.

Duplicate subscriptions may cause:

- Repeated command execution.
- Repeated content notifications.
- Duplicate diagnostics.
- Increased memory consumption.
- Unexpected application behavior.

### 24.4. Resource Disposal

Browser resources should be disposed
when their associated application
components are permanently removed.

Disposal should account for:

- Active asynchronous operations.
- Registered event handlers.
- Browser controllers.
- Native hosting resources.
- Application shutdown state.

### 24.5. Browser Environment Reuse

Reusing compatible browser environments
may reduce initialization overhead
and resource consumption.

Environment reuse should be evaluated
against:

- Security isolation requirements.
- User data folder requirements.
- Browser configuration compatibility.
- Workspace lifecycle.
- Platform limitations.

### 24.6. Workspace Pane Lifecycle

Closing, hiding, moving, or restoring
a workspace pane should not
unnecessarily recreate its browser
environment.

Browser-hosted components should
remain compatible with Twain's
workspace architecture where practical.

### 24.7. Application Shutdown

Application shutdown should conclude
or cancel relevant browser operations
and release associated resources.

Browser processes should not
unnecessarily prevent Twain from
closing successfully.

---

## 25. Browser Process Failure and Recovery

### 25.1. Overview

WebView2 uses browser process
infrastructure that may experience
failures independently of the
native application.

### 25.2. Failure Categories

Potential failure categories include:

- Browser process failure.
- Renderer process failure.
- GPU process failure.
- Browser initialization failure.
- Resource loading failure.
- Unresponsive hosted content.
- JavaScript execution failure.

### 25.3. Failure Detection

WebView2 provides process failure
notification infrastructure.

The application should evaluate
applicable process failure events
and determine the appropriate
recovery behavior.

### 25.4. Recovery Options

Potential recovery approaches include:

- Reloading hosted content.
- Reinitializing the affected component.
- Recreating the browser controller.
- Recreating the browser environment.
- Restoring article document content.
- Reporting an unrecoverable failure.
- Requesting application restart.

The appropriate recovery approach
depends on the failure category.

### 25.5. Article Data Preservation

Browser recovery should prioritize
preservation of the current article
editing session.

A browser process failure should
not unnecessarily cause loss of
unsaved article modifications.

Maintaining authoritative application-side
document state supports recovery.

### 25.6. Repeated Failures

Repeated browser initialization or
process failures should not result
in an uncontrolled recovery loop.

Recovery attempts should provide
useful diagnostic information and
appropriate termination conditions.

---

## 26. Performance Considerations

### 26.1. Overview

Embedded browser functionality may
affect application performance through:

- Browser initialization.
- Browser process creation.
- JavaScript execution.
- HTML rendering.
- Document synchronization.
- Message processing.
- Resource loading.
- Memory consumption.
- GPU utilization.

Performance investigation remains a
separate Twain development workstream.

### 26.2. Startup Performance

Browser initialization may contribute
to application startup duration.

Potential investigation areas include:

- Browser environment creation time.
- Browser controller initialization time.
- Resource loading time.
- Monaco Editor initialization time.
- Repeated environment creation.
- Unnecessary synchronous waiting.

### 26.3. Document Loading Performance

Article document loading may be
affected by:

- Article size.
- Serialization overhead.
- JavaScript execution.
- Editor model creation.
- Syntax highlighting.
- Editor decorations.
- Difference generation.
- Repeated document replacement.

### 26.4. Message Frequency

High-frequency browser messages may
introduce unnecessary overhead.

Potential sources include:

- Cursor movement.
- Selection changes.
- Scrolling.
- Content changes.
- Editor layout changes.
- Mouse movement.

Message frequency should be evaluated
before introducing throttling or
debouncing that could affect
application correctness.

### 26.5. Scrolling Performance

Scrolling responsiveness should be
evaluated across:

- Mouse wheel input.
- Touchpad input.
- Keyboard navigation.
- Large article documents.
- Large difference documents.
- Editor decorations.
- Different display scaling settings.

Twain has previously identified
choppy editor scrolling as an
area requiring investigation.

The cause should not be attributed
to WebView2 without appropriate
performance measurements.

### 26.6. Memory Consumption

Memory consumption may include:

- Browser processes.
- JavaScript execution environments.
- Editor document models.
- Rendered HTML documents.
- Browser caches.
- Native hosting resources.
- Duplicate document representations.

Measurements should distinguish
normal browser process memory
usage from application-specific
resource retention problems.

### 26.7. GPU and Hardware Acceleration

WebView2 may use hardware acceleration
for applicable rendering operations.

Potential investigation areas include:

- GPU process behavior.
- Graphics driver compatibility.
- Remote desktop environments.
- Virtual machines.
- High-resolution displays.
- Multiple monitors.

Hardware acceleration should not
be disabled as a general performance
solution without measured evidence.

### 26.8. Performance Measurements

| Measurement | Purpose |
|-------------|---------|
| Browser Initialization Duration | Measures browser startup overhead. |
| Editor Readiness Duration | Measures time until editing becomes available. |
| Article Loading Duration | Measures document presentation latency. |
| JavaScript Execution Duration | Measures applicable interoperability operations. |
| Message Frequency | Measures communication activity. |
| Preview Rendering Duration | Measures preview presentation latency. |
| Difference Rendering Duration | Measures difference presentation latency. |
| Browser Process Memory | Measures embedded browser resource consumption. |
| UI Responsiveness | Measures native application interaction responsiveness. |
| Scrolling Responsiveness | Measures document navigation behavior. |

Measurements should identify the
application version, runtime version,
article size, and test environment.

---

## 27. Display Scaling and Workspace Integration

### 27.1. Overview

Embedded browser components should
remain compatible with Twain's
workspace and display architecture.

### 27.2. Display Scaling

Display scaling validation should
consider:

- Standard DPI displays.
- High DPI displays.
- Windows display scaling.
- Browser zoom.
- Editor font scaling.
- Native control scaling.

Browser zoom and native application
scaling should remain coordinated.

### 27.3. Multiple Monitors

Multiple monitor environments may
introduce differences in:

- Display resolution.
- DPI scaling.
- Available workspace dimensions.
- Graphics configuration.
- Window positioning.

Embedded browser components should
respond appropriately when application
windows move between monitors.

### 27.4. Workspace Resizing

Browser-hosted components should
respond appropriately to:

- Main window resizing.
- Workspace pane resizing.
- Pane docking.
- Pane restoration.
- Pane visibility changes.
- Application layout changes.

### 27.5. Native Hosting Limitations

Native browser hosting may introduce
platform-specific limitations involving:

- Z-order.
- Clipping.
- Transparency.
- Overlapping controls.
- Popup presentation.
- Input routing.
- Focus behavior.

These limitations should be evaluated
against the selected Avalonia
hosting implementation.

### 27.6. Future Workspace Improvements

Future docking, floating pane,
and multi-monitor functionality
should account for embedded browser
hosting requirements.

Browser-hosted panes should not
unnecessarily restrict the overall
Twain workspace architecture.

---

## 28. Accessibility

### 28.1. Overview

Accessibility requirements apply to
both native and browser-hosted
application components.

### 28.2. Keyboard Accessibility

Browser-hosted functionality should
support appropriate keyboard access
without requiring mouse interaction.

Relevant functionality includes:

- Editor navigation.
- Text selection.
- Find and Replace.
- Undo and Redo.
- Context menu access.
- Focus movement.
- Application command execution.

### 28.3. Screen Reader Compatibility

Accessibility validation should
consider the interaction between:

- Avalonia accessibility infrastructure.
- WebView2 accessibility infrastructure.
- Monaco Editor accessibility support.
- Operating system assistive technologies.

### 28.4. Focus Visibility

Keyboard focus should remain
identifiable when moving between
native and browser-hosted controls.

### 28.5. Text Presentation

Text presentation should support:

- Readable font sizes.
- Appropriate contrast.
- Unicode text.
- Text selection.
- Zoom or scaling.
- Clear difference indicators.

### 28.6. Internationalization

Embedded browser functionality
should support article content
containing:

- Latin scripts.
- Arabic scripts.
- Hebrew scripts.
- Cyrillic scripts.
- Chinese characters.
- Japanese characters.
- Korean characters.
- Indic scripts.
- Combining characters.
- Right-to-left text.
- Supplementary Unicode characters.

Document synchronization should
preserve Unicode content accurately.

### 28.7. Accessibility Regression Testing

Accessibility validation should
be repeated when changes affect:

- Browser hosting.
- Monaco Editor integration.
- Application themes.
- Keyboard shortcuts.
- Workspace navigation.
- Difference presentation.
- Preview presentation.

---

## 29. Diagnostics

### 29.1. Overview

Browser diagnostics should provide
sufficient information to investigate
initialization, rendering, interoperability,
and lifecycle problems.

### 29.2. Diagnostic Information

Potential diagnostic fields include:

| Field | Purpose |
|-------|---------|
| ApplicationVersion | Identifies the applicable Twain release. |
| WebViewSdkVersion | Identifies the application-side SDK version. |
| WebViewRuntimeVersion | Identifies the installed browser runtime. |
| BrowserComponent | Identifies the affected embedded component. |
| InitializationState | Identifies the current initialization stage. |
| Operation | Identifies the operation being performed. |
| MessageType | Identifies an interoperability message category. |
| RequestId | Correlates applicable requests and responses. |
| Duration | Measures operation execution time. |
| ErrorCategory | Identifies the general failure category. |
| ExceptionInformation | Provides applicable technical error information. |
| ProcessFailureKind | Identifies an applicable browser process failure. |

These fields represent proposed
diagnostic information rather than
a verified inventory of current
Twain diagnostic properties.

### 29.3. Diagnostic Categories

Potential diagnostic categories include:

- Browser initialization.
- Runtime availability.
- Resource loading.
- JavaScript execution.
- Message validation.
- Editor synchronization.
- Preview rendering.
- Difference rendering.
- Navigation.
- Browser process failure.
- Browser disposal.
- Performance measurements.

### 29.4. JavaScript Diagnostics

JavaScript diagnostics may assist
with investigating:

- Script execution errors.
- Resource loading failures.
- Editor initialization failures.
- Message serialization problems.
- Unexpected document state.
- Rendering problems.

Diagnostic collection should avoid
unnecessary recording of complete
article content.

### 29.5. Twain Diagnostics Integration

Applicable browser diagnostic events
should integrate with Twain's
centralized diagnostic infrastructure
where practical.

Browser diagnostics should remain
distinguishable from MediaWiki API,
article processing, and application
configuration diagnostics.

### 29.6. User-facing Error Information

User-facing browser errors should
explain:

- Which component failed.
- Whether article content remains available.
- Whether recovery is possible.
- Whether a runtime installation is required.
- Whether application restart is appropriate.
- Where diagnostic information is available.

---

## 30. Application Publishing and Distribution

### 30.1. Overview

WebView2-related dependencies must
remain compatible with Twain's
application publishing and distribution
configuration.

### 30.2. Published Application Requirements

Published application validation
should consider:

- WebView2 SDK assemblies.
- Applicable native loader components.
- Architecture compatibility.
- Browser runtime availability.
- Embedded HTML resources.
- JavaScript resources.
- CSS resources.
- Monaco Editor resources.
- Native hosting dependencies.

### 30.3. Self-contained Deployment

A self-contained .NET deployment
includes the applicable .NET runtime.

It does not automatically include
the Microsoft Edge WebView2 Runtime.

WebView2 Runtime availability must
be evaluated independently.

### 30.4. Single-file Deployment

Single-file publishing may affect
the availability and extraction
behavior of application resources
and native dependencies.

WebView2 integration should be
validated against the actual
published application rather than
only Visual Studio development builds.

### 30.5. Runtime Architecture

Browser hosting dependencies must
remain compatible with the target
application architecture.

Potential Windows deployment targets
include:

- win-x64
- win-arm64
- win-x86

These identifiers represent potential
.NET deployment targets.

Their inclusion does not indicate
that Twain currently supports or
distributes all listed architectures.

### 30.6. Velopack Integration

Velopack packages should contain
the application files required by
the selected WebView2 integration.

Runtime prerequisites and redistribution
requirements should be documented
separately from application packaging.

Additional distribution information
is available in:

[Velopack.md](Velopack.md)

### 30.7. Installed Application Validation

Browser-hosted functionality should
be validated after:

- Initial installation.
- Application update.
- Dependency upgrade.
- Publishing configuration changes.
- Packaging configuration changes.
- Runtime distribution changes.

Successful operation in a development
environment does not independently
establish successful operation in
an installed application.

---

## 31. Cross-platform Architecture

### 31.1. Overview

Microsoft Edge WebView2 is a
Windows-specific embedded browser
technology.

Twain's long-term cross-platform
objectives require evaluation of
alternative browser hosting approaches
for macOS and Linux.

### 31.2. Platform Considerations

| Platform | Potential Embedded Browser Technology |
|----------|---------------------------------------|
| Windows | Microsoft Edge WebView2 |
| macOS | WKWebView or another compatible browser host |
| Linux | WebKitGTK, Chromium-based hosting, or another compatible browser host |

The listed alternatives represent
potential technologies for evaluation.

No alternative browser technology
has been selected solely through
its inclusion in this document.

### 31.3. Browser Host Abstraction

A future browser host abstraction
may provide common application-level
capabilities for different platform
implementations.

Potential capabilities include:

- Asynchronous initialization.
- Local resource loading.
- HTML presentation.
- JavaScript execution.
- Structured message communication.
- Navigation management.
- Browser readiness notification.
- Browser process failure notification.
- Theme synchronization.
- Focus management.
- Resource disposal.

### 31.4. Illustrative Browser Host Interface

A conceptual interface may resemble:

```csharp
public interface IEmbeddedBrowserHost : IAsyncDisposable
{
    bool IsReady { get; }

    Task InitializeAsync(
        CancellationToken cancellationToken);

    Task NavigateAsync(
        Uri destination,
        CancellationToken cancellationToken);

    Task<string?> ExecuteScriptAsync(
        string script,
        CancellationToken cancellationToken);

    event EventHandler<BrowserMessageEventArgs>?
        MessageReceived;
}
```

This interface is illustrative.

It is not an existing verified
Twain interface or an approved
final architecture.

Actual abstraction design should
consider platform capabilities,
security requirements, UI threading,
and lifecycle differences.

### 31.5. JavaScript Bridge Portability

WebView2-specific JavaScript interfaces,
including window.chrome.webview,
should be isolated where practical.

A platform-independent application
messaging layer may allow shared
editor resources to communicate
with different browser hosts.

Platform-specific communication
details should remain within
the applicable interoperability
implementation.

### 31.6. Alternative Browser Evaluation

Potential browser technologies should
be evaluated against:

- Operating system compatibility.
- Avalonia integration.
- Monaco Editor compatibility.
- JavaScript interoperability.
- HTML rendering compatibility.
- Security maintenance.
- Accessibility.
- Keyboard handling.
- Workspace integration.
- Distribution size.
- Native dependencies.
- Licensing.
- Performance.
- Maintenance requirements.

### 31.7. Rendering Engine Differences

Different browser engines may
introduce differences involving:

- JavaScript behavior.
- CSS rendering.
- Font rendering.
- Clipboard handling.
- Keyboard events.
- Scrolling.
- Browser storage.
- Security policies.
- Accessibility.
- Resource loading.

Shared web resources should avoid
unnecessary dependence on
Chromium-specific behavior where
practical.

### 31.8. Cross-platform Validation

Each supported platform should
be independently validated for:

- Browser initialization.
- Monaco Editor initialization.
- Article loading.
- Article editing.
- Undo and Redo.
- Selection synchronization.
- Preview presentation.
- Difference presentation.
- Theme integration.
- Keyboard shortcuts.
- Context menus.
- Application packaging.
- Resource disposal.

### 31.9. Development Scope

Cross-platform target framework
migration remains a separate
Twain development workstream.

The current Windows WebView2
implementation should remain
functional while alternative
browser hosting approaches are
evaluated.

---

## 32. Dependency Upgrade Procedure

WebView2 dependency upgrades should
be performed incrementally and
independently of unrelated
architectural changes where practical.

### 32.1. Pre-upgrade Review

Before upgrading:

1. Identify the installed WebView2 SDK version.
2. Identify applicable hosting dependencies.
3. Identify the current runtime distribution model.
4. Review upstream release notes.
5. Review breaking changes.
6. Review API deprecations.
7. Review runtime compatibility requirements.
8. Review security advisories.
9. Review native architecture requirements.
10. Review redistribution requirements.
11. Establish a known working application baseline.

### 32.2. Dependency Update

1. Update the applicable NuGet references.
2. Update associated hosting dependencies where required.
3. Restore application dependencies.
4. Review browser initialization logic.
5. Review browser configuration.
6. Review JavaScript interoperability.
7. Review navigation and security configuration.
8. Review lifecycle event handling.
9. Rebuild the Twain solution.
10. Execute the complete automated test suite.

### 32.3. Editor Validation

Validate:

- Browser initialization.
- Monaco Editor initialization.
- Article document loading.
- Article content synchronization.
- Text selection.
- Undo.
- Redo.
- Find and Replace.
- Context menu operations.
- Keyboard shortcuts.
- Theme changes.
- Editor focus restoration.

### 32.4. Presentation Validation

Validate:

- Article preview rendering.
- Article difference rendering.
- HTML resource loading.
- Unicode rendering.
- External link handling.
- Display scaling.
- Workspace resizing.
- Theme compatibility.

### 32.5. Lifecycle Validation

Validate:

- Application startup.
- Repeated article loading.
- Browser component visibility changes.
- Workspace pane changes.
- Browser process failure handling.
- Resource disposal.
- Application shutdown.

### 32.6. Distribution Validation

1. Publish the Twain application.
2. Verify required browser dependencies.
3. Generate Velopack distribution assets.
4. Install the application.
5. Validate browser-hosted functionality.
6. Validate updating from a previous release.
7. Review applicable diagnostic information.

### 32.7. Completion

After successful validation:

- Update relevant documentation.
- Update applicable dependency records.
- Update third-party notices where required.
- Record significant compatibility changes.
- Commit dependency changes separately
  where practical.
- Retain the ability to revert the
  upgrade if regressions are identified.

---

## 33. Regression Testing

### 33.1. Overview

WebView2 regression testing should
cover application-side interoperability,
browser-hosted functionality, and
installed application behavior.

### 33.2. Automated Testing

Potential automated test areas include:

| Test Area | Expected Result |
|-----------|-----------------|
| Message serialization | Article content is transferred without corruption. |
| Message validation | Unexpected or malformed messages are rejected. |
| Document synchronization | Native and browser document state remain consistent. |
| Stale messages | Obsolete document messages do not modify the current article. |
| Position conversion | Document positions are converted correctly. |
| Command routing | Commands reach the intended application component. |
| Initialization state | Commands respect browser readiness. |
| Navigation policy | Unexpected navigation is handled appropriately. |
| Error handling | Browser failures produce appropriate application results. |
| Theme configuration | Applicable theme information is transferred correctly. |
| Cancellation | Obsolete operation results are ignored. |
| Resource lifecycle | Event subscriptions and resources are managed appropriately. |

This table describes intended
regression coverage.

It does not indicate that every
listed scenario currently has
an automated test.

### 33.3. Integration Testing

Integration testing may be required
for:

- Actual WebView2 initialization.
- JavaScript execution.
- Native message handling.
- Monaco Editor interaction.
- Browser navigation.
- HTML rendering.
- Browser process recovery.
- Browser resource disposal.

### 33.4. Manual Testing

Manual testing remains important
for validating:

- Keyboard interaction.
- Mouse interaction.
- Touchpad scrolling.
- Editor selection.
- Focus restoration.
- Context menus.
- Visual rendering.
- Accessibility.
- Display scaling.
- Multiple monitor behavior.
- Installed application functionality.

### 33.5. Representative Article Testing

Representative article documents
should include:

- Small articles.
- Large articles.
- Articles containing many templates.
- Articles containing many references.
- Articles containing numerous wikilinks.
- Articles containing HTML markup.
- Articles containing Unicode characters.
- Articles containing right-to-left text.
- Articles containing multiline selections.
- Articles containing code examples.

---

## 34. Validation Checklists

### 34.1. Browser Initialization

- [ ] Required runtime is available.
- [ ] Browser environment initializes successfully.
- [ ] Browser host initializes successfully.
- [ ] Required web resources load successfully.
- [ ] JavaScript initialization completes.
- [ ] Monaco Editor initializes successfully.
- [ ] Readiness notifications are received.
- [ ] Application commands become available appropriately.
- [ ] Initialization failures produce useful diagnostics.

### 34.2. Article Editing

- [ ] Article content loads correctly.
- [ ] Original article content is preserved.
- [ ] Processed article content loads correctly.
- [ ] Manual editing operates correctly.
- [ ] Native document state remains synchronized.
- [ ] Unicode content is preserved.
- [ ] Undo operates correctly.
- [ ] Redo operates correctly.
- [ ] Find and Replace operates correctly.
- [ ] Context menu actions operate correctly.
- [ ] Editor selection remains accurate.
- [ ] Editor focus is restored appropriately.
- [ ] Save uses the intended current document.
- [ ] Skip does not retain obsolete article content.
- [ ] Stop operates correctly.

### 34.3. Article Analysis Integration

- [ ] Article Alert navigation selects the intended location.
- [ ] Wikilink navigation selects the intended occurrence.
- [ ] Redirect navigation operates correctly.
- [ ] Duplicate wikilink occurrences remain distinguishable.
- [ ] Delinking modifies the intended occurrence.
- [ ] Obsolete analysis positions are handled appropriately.
- [ ] Article analysis does not unintentionally modify content.

### 34.4. Preview and Difference Presentation

- [ ] Article preview renders correctly.
- [ ] Difference presentation renders correctly.
- [ ] Displayed content corresponds to the current article.
- [ ] Added content remains identifiable.
- [ ] Removed content remains identifiable.
- [ ] Unicode content renders correctly.
- [ ] External links are handled appropriately.
- [ ] Large documents remain usable.
- [ ] Theme changes are reflected correctly.

### 34.5. Workspace and Appearance

- [ ] Browser components resize correctly.
- [ ] Workspace pane changes operate correctly.
- [ ] Legacy theme operates correctly.
- [ ] Modern Light theme operates correctly.
- [ ] Modern Dark theme operates correctly.
- [ ] Display scaling operates correctly.
- [ ] Focus indicators remain visible.
- [ ] Keyboard shortcuts operate correctly.
- [ ] Multiple monitor behavior is acceptable.

### 34.6. Security

- [ ] Unexpected navigation is handled appropriately.
- [ ] JavaScript messages are validated.
- [ ] Privileged messages originate from expected sources.
- [ ] Article content is serialized appropriately.
- [ ] Untrusted content cannot invoke privileged commands.
- [ ] Browser permissions are appropriately restricted.
- [ ] Sensitive authentication information remains protected.
- [ ] Certificate errors are not bypassed automatically.
- [ ] Runtime security requirements are satisfied.

### 34.7. Lifecycle and Distribution

- [ ] Application startup succeeds.
- [ ] Repeated article loading remains reliable.
- [ ] Duplicate event subscriptions are avoided.
- [ ] Browser failures are handled appropriately.
- [ ] Browser resources are released appropriately.
- [ ] Application shutdown succeeds.
- [ ] Published application starts successfully.
- [ ] Installed application starts successfully.
- [ ] Updated application starts successfully.
- [ ] Browser-hosted functionality remains available
      after application updating.

---

## 35. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Browser component remains empty. | Initialization failure or missing resources. | Review browser readiness, runtime availability, and resource loading. |
| Editor remains empty after Start. | Document synchronization or editor presentation problem. | Review article loading, native layout, editor readiness, and document messages. |
| Monaco Editor does not initialize. | Missing resources or JavaScript initialization failure. | Review packaged resources and JavaScript diagnostics. |
| Browser initialization fails. | Missing runtime or incompatible environment. | Review runtime availability and initialization exceptions. |
| Article content appears corrupted. | Incorrect serialization or position conversion. | Review native and JavaScript content transfer. |
| Editor content differs from saved content. | Stale document synchronization. | Review editing session state and save operation content. |
| Undo does not operate correctly. | Command routing or editor history problem. | Review native command handling and Monaco Editor history. |
| Redo behaves unexpectedly. | Grouped operations or document replacement. | Review editor history and synchronization behavior. |
| Editor selection is incorrect. | Position conversion or stale document offsets. | Review line, column, offset, and document version handling. |
| Delink modifies the wrong occurrence. | Incorrect occurrence selection or stale position information. | Review wikilink occurrence identity and selection synchronization. |
| Editor scrolling is choppy. | Rendering, input, layout, or message processing overhead. | Measure scrolling behavior and isolate the responsible component. |
| Editor loses focus unexpectedly. | Native hosting or focus restoration problem. | Review Avalonia and browser focus coordination. |
| Keyboard shortcut does not work. | Native, browser, or Monaco shortcut conflict. | Review command routing and accelerator handling. |
| Context menu discards selection. | Selection or focus management problem. | Review context menu lifecycle and selection preservation. |
| Preview is outdated. | Obsolete asynchronous result. | Review preview request ordering and article identity. |
| Difference presentation is incorrect. | Stale document state or rendering problem. | Review source content, difference generation, and presentation. |
| Theme changes are not reflected. | Missing appearance synchronization. | Review theme messages and embedded stylesheets. |
| Browser memory usage increases continuously. | Retained models, event handlers, or browser resources. | Review component lifecycle and memory measurements. |
| Application shutdown is delayed. | Active browser operations or incomplete disposal. | Review cancellation and resource cleanup. |
| Browser works in Debug but not after installation. | Missing published resources or native dependencies. | Compare development and installed application files. |
| Browser fails following an update. | Dependency or resource compatibility problem. | Review installed package contents and runtime compatibility. |
| Browser content opens unexpected websites. | Navigation policy problem. | Review navigation and new window event handling. |
| Browser fails on macOS or Linux. | WebView2 platform incompatibility. | Review the separate cross-platform browser hosting workstream. |

Troubleshooting should distinguish WebView2
problems from Monaco Editor, Avalonia,
MediaWiki API, application processing,
and workspace architecture problems.

---

## 36. Known Limitations

Current WebView2-related considerations include:

- Microsoft Edge WebView2 is Windows-specific.
- Cross-platform browser hosting requires
  additional architectural work.
- Browser initialization introduces
  asynchronous readiness requirements.
- Browser runtime availability must
  be evaluated independently of the
  .NET runtime.
- Browser processes contribute to
  application resource consumption.
- Native browser hosting may introduce
  workspace and layout limitations.
- Native and browser keyboard shortcuts
  may conflict.
- Browser and native document state
  require explicit synchronization.
- Asynchronous messages may become
  obsolete following article changes.
- Browser runtime updates may affect
  rendering or application behavior.
- Embedded browser content introduces
  additional security considerations.
- Automated unit testing does not
  replace actual browser integration
  testing.
- Browser performance requires measured
  investigation rather than assumptions.
- Browser-hosted CAPTCHA compatibility
  depends on the applicable provider
  and MediaWiki integration requirements.

These considerations should be reviewed
as Twain's presentation infrastructure
continues to evolve.

---

## 37. Future Improvements

The following improvements may be
considered during future development
cycles.

| ID | Improvement |
|----|-------------|
| WV2-01 | Document the exact current WebView2 hosting implementation. |
| WV2-02 | Document authoritative SDK and runtime requirements. |
| WV2-03 | Document the current runtime distribution model. |
| WV2-04 | Establish explicit browser initialization states. |
| WV2-05 | Improve browser readiness diagnostics. |
| WV2-06 | Improve editor readiness diagnostics. |
| WV2-07 | Establish structured interoperability message contracts. |
| WV2-08 | Establish message origin and payload validation. |
| WV2-09 | Introduce request correlation where appropriate. |
| WV2-10 | Improve stale document message protection. |
| WV2-11 | Improve native and browser document synchronization. |
| WV2-12 | Reduce unnecessary complete document replacement. |
| WV2-13 | Improve Undo and Redo operation grouping. |
| WV2-14 | Improve editor selection synchronization. |
| WV2-15 | Centralize document position conversion. |
| WV2-16 | Improve editor focus restoration. |
| WV2-17 | Review browser accelerator key conflicts. |
| WV2-18 | Improve application context menu integration. |
| WV2-19 | Improve preview refresh coordination. |
| WV2-20 | Improve difference refresh coordination. |
| WV2-21 | Improve browser theme synchronization. |
| WV2-22 | Review embedded browser navigation policy. |
| WV2-23 | Review browser permission handling. |
| WV2-24 | Review trusted and untrusted content isolation. |
| WV2-25 | Review browser user data folder configuration. |
| WV2-26 | Establish browser cache management guidance. |
| WV2-27 | Improve browser process failure recovery. |
| WV2-28 | Improve unsaved document recovery following browser failure. |
| WV2-29 | Review browser environment reuse. |
| WV2-30 | Review browser event subscription lifecycle. |
| WV2-31 | Improve browser resource disposal. |
| WV2-32 | Establish browser initialization performance measurements. |
| WV2-33 | Establish editor readiness performance measurements. |
| WV2-34 | Measure native and JavaScript message frequency. |
| WV2-35 | Investigate editor scrolling responsiveness. |
| WV2-36 | Evaluate browser memory consumption. |
| WV2-37 | Evaluate large article rendering performance. |
| WV2-38 | Evaluate high DPI and multiple monitor behavior. |
| WV2-39 | Review browser accessibility integration. |
| WV2-40 | Expand Unicode and internationalization validation. |
| WV2-41 | Expand automated interoperability regression tests. |
| WV2-42 | Establish browser integration smoke tests. |
| WV2-43 | Improve published application browser validation. |
| WV2-44 | Evaluate platform-independent browser host abstractions. |
| WV2-45 | Isolate WebView2-specific JavaScript interoperability. |
| WV2-46 | Evaluate macOS browser hosting alternatives. |
| WV2-47 | Evaluate Linux browser hosting alternatives. |
| WV2-48 | Evaluate shared browser resource portability. |
| WV2-49 | Establish cross-platform browser compatibility requirements. |
| WV2-50 | Improve browser-related troubleshooting documentation. |

These identifiers are local documentation
references and do not replace the
project's formal development task
register.

Implementation is subject to development
priorities, architectural review,
security requirements, and compatibility
requirements.

The following related areas remain
separate development workstreams:

- Monaco Editor modernization.
- Avalonia workspace modernization.
- Cross-platform target framework migration.
- CAPTCHA integration.
- Article preview modernization.
- Article difference modernization.
- Wikilink management.
- Article Alerts modernization.
- Application accessibility.
- Keyboard shortcut modernization.
- Application diagnostic infrastructure.
- Published application size optimization.
- Performance investigation.

---

## 38. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
- Code Health Assessment.
- Developer and Contributor Guide.
- Keyboard Shortcut Map.
- Build, Packaging, and Release Procedures.
- Installation and Updating Guide.
- Troubleshooting and Diagnostics Guide.
- Documentation Standards and Templates.

Related development documentation:

- [Monaco Editor](Monaco.md)
- [Avalonia](Avalonia.md)
- [Roslyn](Roslyn.md)
- [NUnit](NUnit.md)
- [Velopack](Velopack.md)
- [Nerdbank.GitVersioning](Nerdbank.GitVersioning.md)
- [GitHub Actions](GitHubActions.md)
- [.NET](DotNet.md)
- [MediaWiki API](MediaWikiAPI.md)

External documentation:

- [Microsoft Edge WebView2 Documentation](https://learn.microsoft.com/microsoft-edge/webview2/)
- [WebView2 API Reference](https://learn.microsoft.com/microsoft-edge/webview2/webview2-api-reference)
- [WebView2 Runtime Distribution](https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution)
- [WebView2 Security Guidance](https://learn.microsoft.com/microsoft-edge/webview2/concepts/security)
- [WebView2 User Data Folder](https://learn.microsoft.com/microsoft-edge/webview2/concepts/user-data-folder)
- [WebView2 Threading Model](https://learn.microsoft.com/microsoft-edge/webview2/concepts/threading-model)
- [WebView2 Process Model](https://learn.microsoft.com/microsoft-edge/webview2/concepts/process-model)
- [WebView2 Feedback Repository](https://github.com/MicrosoftEdge/WebView2Feedback)
- [WebView2 NuGet Package](https://www.nuget.org/packages/Microsoft.Web.WebView2)
- [Monaco Editor](https://github.com/microsoft/monaco-editor)
- [Avalonia Documentation](https://docs.avaloniaui.net/)
- [Chromium Project](https://www.chromium.org/)
- [WebKit](https://webkit.org/)
- [WebKitGTK](https://webkitgtk.org/)

---

## 39. Document Maintenance

This document should be reviewed
whenever changes materially affect
Twain's embedded browser, editor,
presentation, or interoperability
infrastructure.

Relevant changes include:

- WebView2 SDK upgrades.
- Browser runtime distribution changes.
- Avalonia hosting changes.
- Monaco Editor upgrades.
- Browser initialization changes.
- Embedded resource changes.
- JavaScript bridge changes.
- Message contract changes.
- Document synchronization changes.
- Editor command changes.
- Selection management changes.
- Preview presentation changes.
- Difference presentation changes.
- Theme integration changes.
- Keyboard shortcut changes.
- Navigation policy changes.
- Browser security changes.
- Browser permission changes.
- Authentication integration changes.
- Browser lifecycle changes.
- Browser recovery changes.
- Diagnostic infrastructure changes.
- Publishing configuration changes.
- Platform support changes.
- Browser performance improvements.
- Accessibility improvements.

The document should distinguish
implemented functionality from
proposed or planned improvements.

Historical browser integration
information should be retained
where it provides useful migration,
compatibility, attribution, or
troubleshooting context.

### 39.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial WebView2 development documentation covering embedded browser hosting, Monaco Editor integration, preview and difference presentation, interoperability, security, lifecycle management, and future cross-platform requirements. |
