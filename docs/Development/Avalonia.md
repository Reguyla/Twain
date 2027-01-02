
# Avalonia

## 1. Overview

Twain uses Avalonia as its primary user interface framework.

Avalonia is an open-source, cross-platform .NET user interface framework that supports the development of desktop applications across multiple operating systems.

Avalonia replaces the Windows Forms user interface architecture inherited from AutoWikiBrowser and provides the foundation for Twain's modern user interface.

Within Twain, Avalonia is primarily used for:

- Application windows and dialogs.
- Workspace management.
- Navigation controls.
- Article processing controls.
- Article list management.
- Preferences and configuration interfaces.
- Custom module development interfaces.
- Application themes and styling.
- Data binding.
- User interaction and event handling.
- Keyboard navigation.
- Accessibility.
- Integration with external editor and rendering components.

The adoption of Avalonia represents a significant architectural transition from the original AutoWikiBrowser application.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | Avalonia |
| Developer | Avalonia UI and its contributors |
| Repository | https://github.com/AvaloniaUI/Avalonia |
| Documentation | https://docs.avaloniaui.net/ |
| Website | https://avaloniaui.net/ |
| Distribution | NuGet |
| License | MIT for the core Avalonia framework |
| Twain Target Framework | .NET 10 |
| User Interface Markup | AXAML |
| Architectural Pattern | Model-View-ViewModel (MVVM) |
| Previous Technology | Windows Forms |
| Current Twain Distribution Platform | Windows |
| Intended Future Platforms | Windows, macOS, and Linux |

Avalonia's support for multiple operating systems does not independently establish Twain compatibility with those operating systems.

Platform compatibility must be validated across the complete application and its dependencies.

### 2.1. NuGet Packages

Avalonia provides several packages commonly associated with desktop application development.

| Package | Purpose |
|---------|---------|
| Avalonia | Core user interface framework. |
| Avalonia.Desktop | Desktop application hosting and platform integration. |
| Avalonia.Themes.Fluent | Fluent theme resources and control styling. |
| Avalonia.Themes.Simple | Simplified theme resources and control styling. |
| Avalonia.Controls.DataGrid | DataGrid controls for structured tabular information. |
| Avalonia.Diagnostics | Development-time user interface diagnostic tools. |
| Avalonia.Fonts.Inter | Integration of the Inter font family. |

This table describes relevant Avalonia packages and does not indicate that every package is currently referenced by Twain.

The authoritative package references and versions are maintained in the applicable project files or centralized package management configuration.

### 2.2. Dependency Compatibility

Avalonia packages should use mutually compatible versions.

Dependency upgrades should consider compatibility with:

- The Twain target framework.
- Desktop application hosting.
- Application themes.
- Custom control styles.
- DataGrid controls.
- External user interface components.
- Editor integration.
- Platform-specific services.
- Application packaging and distribution.

---

## 3. Licensing

The core Avalonia framework is distributed under the MIT License.

The upstream license is available at:

https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md

Twain must preserve applicable third-party copyright notices and license information when distributing Avalonia components.

Additional Avalonia-related packages, commercial products, extensions, fonts, and third-party controls may have separate licensing requirements.

The licensing terms of each dependency should be evaluated independently.

Dependency upgrades should include a review of:

- Upstream licensing requirements.
- Copyright notices.
- Transitive dependency licenses.
- Third-party control licenses.
- Font licenses.
- Applicable distribution notices.

The use of Avalonia does not change Twain's existing licensing obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Windows Forms Architecture

The original AutoWikiBrowser application used Windows Forms as its primary user interface framework.

The historical architecture included:

- Windows Forms windows and dialogs.
- Designer-generated user interface code.
- Windows Forms controls.
- Event-driven application behavior.
- Windows-specific user interface dependencies.
- Direct interaction between user interface components and application processing logic.

Although this architecture supported the original application requirements, it introduced limitations affecting:

- Cross-platform compatibility.
- User interface modernization.
- Separation of concerns.
- Automated testing.
- Workspace flexibility.
- Theme management.
- Accessibility.
- Long-term maintainability.

### 4.2. Migration to Avalonia

Twain replaces the historical Windows Forms user interface with Avalonia-based windows, controls, views, and view models.

The objectives of this migration include:

- Establishing a modern user interface.
- Improving separation between presentation and application logic.
- Supporting configurable application themes.
- Improving workspace flexibility.
- Improving maintainability.
- Supporting modern data binding.
- Reducing Windows Forms dependencies.
- Establishing a foundation for future cross-platform compatibility.
- Improving user interface consistency.
- Supporting future accessibility improvements.

The migration is intended to preserve required application functionality while allowing the user interface architecture to evolve.

### 4.3. Legacy User Interface Compatibility

Historical Windows Forms terminology, class names, configuration formats, and compatibility components may remain relevant to migration and maintenance activities.

Legacy components should not be retained solely to preserve obsolete architectural patterns.

Remaining compatibility requirements should be evaluated independently before legacy functionality is removed.

---

## 5. Twain Architecture

### 5.1. Project Responsibilities

Avalonia-related functionality is primarily associated with the following Twain projects.

| Project | Responsibility |
|---------|----------------|
| Twain.Desktop | Desktop application entry point, initialization, and hosting. |
| Twain.UI | Avalonia windows, views, view models, controls, themes, and workspace infrastructure. |
| Twain.Core | Core processing, parsing, wiki communication, and application functionality. |
| Twain.CustomModules | Custom module compilation and execution infrastructure. |
| Twain.Diagnostics | Diagnostic information collection and related infrastructure. |
| Twain.Tests | Automated validation of application behavior and supported user interface logic. |

User interface implementation should generally reside within Twain.UI.

Core application functionality should avoid unnecessary dependencies on Avalonia or other presentation technologies.

### 5.2. Architectural Separation

The intended architectural separation is:

- Desktop hosting initializes the application.
- User interface components present application functionality.
- View models expose presentation state and behavior.
- Core services perform application operations.
- Specialized projects provide their respective domain functionality.
- Diagnostic infrastructure collects relevant operational information.

Application services should not require direct access to windows or user interface controls unless their responsibilities explicitly involve presentation.

### 5.3. Model-View-ViewModel

Twain uses the Model-View-ViewModel architectural pattern where practical.

| Component | Responsibility |
|-----------|----------------|
| Model | Represents application data, domain concepts, and application state. |
| View | Presents information and user interface controls. |
| ViewModel | Exposes presentation state, commands, and behavior to the View. |

MVVM supports:

- Separation of concerns.
- Data binding.
- Testable presentation logic.
- Reusable application behavior.
- Reduced dependency on individual user interface controls.

The use of MVVM does not prohibit appropriate code-behind implementation.

Code-behind may be appropriate for behavior directly associated with a View, window lifecycle, focus management, or control-specific interaction.

### 5.4. Principal Components

Important components associated with the Twain user interface include:

| Component | Responsibility |
|-----------|----------------|
| ShellWindow | Provides the primary application window. |
| ShellViewModel | Coordinates application presentation state and shell behavior. |
| WorkspaceView | Presents the application workspace. |
| WorkspacePaneHost | Hosts individual workspace panes. |
| ArticleEditorView | Presents the article editing interface. |
| ArticleAlertsView | Presents detected article alerts. |
| MakeListControl | Provides article list generation and management functionality. |
| ProfilesWindow | Presents profile configuration and selection functionality. |
| ThemeManager | Coordinates application theme selection and application. |
| PleaseWaitWindow | Presents progress and cancellation information for applicable operations. |
| ErrorHandlerWindow | Presents application error information. |

This list is not exhaustive.

Component names and responsibilities should be reviewed when the user interface architecture changes.

---

## 6. Application Hosting and Lifecycle

### 6.1. Desktop Application Hosting

Twain.Desktop provides the desktop application entry point and hosting infrastructure.

Application initialization may include:

- Runtime initialization.
- Avalonia application initialization.
- Configuration loading.
- Theme initialization.
- Service initialization.
- Diagnostic infrastructure initialization.
- Main window creation.
- Desktop application lifetime management.

Application startup responsibilities should remain separate from individual feature implementations.

### 6.2. Application Startup

Startup operations should avoid unnecessarily delaying presentation of the application interface.

Potentially expensive initialization operations should be evaluated for:

- Deferred execution.
- Background execution.
- Lazy initialization.
- Progress reporting.
- Cancellation.
- Error recovery.

Startup optimization should be supported by measurable performance evidence.

### 6.3. Application Shutdown

Application shutdown may involve:

- Stopping active processing operations.
- Cancelling applicable background tasks.
- Persisting application preferences.
- Persisting workspace state.
- Releasing application resources.
- Closing external rendering components.
- Completing applicable diagnostic operations.

Twain provides application exit confirmation behavior that may include information about the current editing session.

Shutdown behavior should avoid unnecessary data loss or incomplete application operations.

### 6.4. Window Lifetime

Windows and dialogs should have clearly defined ownership and lifetime behavior.

Relevant considerations include:

- Modal and non-modal presentation.
- Parent window ownership.
- Window activation.
- Focus restoration.
- Cancellation.
- Resource disposal.
- Event subscription cleanup.
- Multiple window instances.

Closing a window should not leave unnecessary references or background operations active.

---

## 7. AXAML and User Interface Development

### 7.1. Overview

Avalonia uses XAML-based markup, commonly stored in files with the .axaml extension, to define user interfaces.

AXAML files may define:

- Windows.
- User controls.
- Layout containers.
- Data bindings.
- Styles.
- Resources.
- Templates.
- Commands.
- Control properties.
- Accessibility properties.

Associated C# files may provide code-behind behavior.

### 7.2. File Organization

User interface files should use descriptive names that reflect their responsibilities.

Examples include:

| File | Purpose |
|------|---------|
| ShellWindow.axaml | Primary application window layout. |
| ShellWindow.axaml.cs | Shell window code-behind behavior. |
| ShellViewModel.cs | Shell presentation state and behavior. |
| ArticleEditorView.axaml | Article editor presentation. |
| ArticleEditorView.axaml.cs | Article editor view-specific behavior. |

Related Views, ViewModels, and supporting components should be organized according to their functional responsibilities.

### 7.3. Layout Containers

Avalonia provides multiple layout containers.

| Container | Purpose |
|-----------|---------|
| Grid | Arranges controls using rows and columns. |
| StackPanel | Arranges controls sequentially in a specified orientation. |
| DockPanel | Arranges controls along the edges of a container. |
| WrapPanel | Arranges controls with wrapping behavior. |
| Canvas | Supports explicitly positioned controls. |
| Border | Provides visual containment, borders, padding, and backgrounds. |
| ScrollViewer | Provides scrolling for content exceeding available space. |
| ContentControl | Hosts content within a control. |

Layout selection should reflect the intended behavior of the interface.

Fixed dimensions should be avoided where they unnecessarily restrict resizing, accessibility, localization, or display scaling.

### 7.4. Data Binding

Data binding connects user interface properties to application presentation state.

Bindings may support:

- Displaying application data.
- Editing application preferences.
- Updating control availability.
- Updating control visibility.
- Presenting collection data.
- Executing commands.
- Synchronizing application state.

Binding behavior should be explicit where ambiguity could result in incorrect updates.

Relevant binding considerations include:

- Binding source.
- Binding path.
- Binding mode.
- Update behavior.
- Data type compatibility.
- Null handling.
- Property change notifications.

Compiled bindings should be considered where appropriate to improve validation and reduce runtime binding errors.

### 7.5. Property Change Notifications

View models should provide appropriate property change notifications when presentation state changes.

Collection changes should be communicated through suitable observable collection mechanisms.

Property changes should not require unnecessary recreation of entire Views or large collections.

### 7.6. Commands and Event Handlers

Commands should be considered for application actions that represent reusable presentation behavior.

Event handlers may remain appropriate for:

- Window lifecycle events.
- Control-specific interaction.
- Pointer events.
- Focus management.
- External component integration.
- View-specific behavior.

Application processing logic should not be unnecessarily duplicated across commands and event handlers.

### 7.7. Code-behind

Code-behind should primarily contain behavior associated with the corresponding View.

Examples include:

- Initializing user interface components.
- Managing focus.
- Responding to window lifecycle events.
- Handling control-specific events.
- Coordinating presentation behavior.
- Interacting with external rendering controls.

Business rules, parsing logic, wiki communication, and other core functionality should generally reside outside code-behind.

---

## 8. Workspace Architecture

### 8.1. Overview

Twain uses a workspace-oriented user interface architecture.

The workspace provides a foundation for organizing application functionality into distinct regions rather than relying exclusively on a single fixed application layout.

Workspace components may include:

- Article editor.
- Article list.
- Diff presentation.
- Processing options.
- Article alerts.
- Wikilink analysis.
- Navigation controls.
- Supporting tools.

### 8.2. Workspace Panes

A workspace pane represents an individual functional region within the application.

| Pane | Purpose |
|------|---------|
| Article Editor | Displays and supports modification of wikitext. |
| Article List | Displays and manages pages queued for processing. |
| Diff | Presents differences between original and modified content. |
| Options | Presents applicable editing and processing configuration. |
| Alerts | Presents detected article conditions requiring attention. |
| Wikilink Analysis | Presents information concerning wikilinks and their classifications. |

The available panes and their presentation may evolve as workspace development continues.

### 8.3. Pane Management

Workspace management may support:

- Pane visibility.
- Pane activation.
- Pane positioning.
- Pane sizing.
- Pane pinning.
- Pane locking.
- Workspace layout persistence.

Individual pane capabilities depend on the current implementation.

Future workspace enhancements may include:

- Additional docking capabilities.
- User-configurable pane ordering.
- Detachable panes.
- Multiple workspace layouts.
- Multi-monitor support.
- Workspace profiles.
- Restoration of customized layouts.

These enhancements should not be considered implemented unless explicitly documented and validated.

### 8.4. Workspace State

Workspace state should be managed independently from the content displayed within individual panes where practical.

Relevant state may include:

- Pane visibility.
- Active pane.
- Pane dimensions.
- Layout configuration.
- Pinned state.
- Locked state.
- Selected workspace configuration.

Persisted workspace state should be validated before restoration.

Invalid or obsolete layout configurations should not prevent application startup.

### 8.5. Navigation

Navigation controls provide access to application functionality and supporting tools.

Navigation behavior should remain consistent across application themes.

Navigation controls should provide:

- Descriptive labels.
- Appropriate icons.
- Accessible names.
- Tooltips where useful.
- Clear indication of available actions.
- Consistent keyboard interaction.

Navigation appearance should remain separate from the underlying application actions.

---

## 9. Windows and Dialogs

### 9.1. Window Categories

Twain uses windows and dialogs for functionality that is not always appropriate within the primary workspace.

Examples include:

- Profiles.
- Preferences.
- Find and Replace.
- Custom module configuration.
- Expression evaluation.
- Regex Tester.
- Database Scanner.
- List Comparer.
- List Splitter.
- CAPTCHA verification.
- Administrative actions.
- Error reporting.
- Application information.

### 9.2. Dialog Behavior

Dialogs should provide predictable interaction behavior.

Relevant considerations include:

- Appropriate window ownership.
- Clear confirmation and cancellation actions.
- Keyboard accessibility.
- Initial focus.
- Focus restoration.
- Resizing where appropriate.
- Validation feedback.
- Consistent button placement.
- Appropriate handling of window closure.

Closing a dialog without confirmation should not unintentionally apply pending changes.

### 9.3. Confirmation Dialogs

Confirmation dialogs should be used where an operation may:

- Delete information.
- Clear substantial user configuration.
- Discard unsaved changes.
- Terminate an active operation.
- Perform a consequential administrative action.
- Exit the application unexpectedly.

Confirmation dialogs should clearly identify the action and its consequences.

Unnecessary confirmations should be avoided for routine, reversible operations.

### 9.4. Window Sizing

Window layouts should accommodate their intended content without requiring excessive horizontal or vertical scrolling.

Minimum dimensions may be appropriate where required to preserve usability.

Window sizing should consider:

- Display resolution.
- Display scaling.
- Content length.
- User-configurable font sizes.
- Localization.
- Accessibility.
- Multiple monitor configurations.

Fixed window dimensions should not be treated as a substitute for responsive layout design.

---

## 10. Theme and Appearance Management

### 10.1. Overview

Twain supports configurable application appearance through its theme infrastructure.

Themes should affect presentation without changing the underlying functionality of application features.

### 10.2. Theme Direction

The intended long-term Twain theme collection consists of:

| Theme | Description |
|-------|-------------|
| Legacy | A modernized appearance inspired by the original AutoWikiBrowser interface. |
| Modern Light | A contemporary light appearance. |
| Modern Dark | A contemporary dark appearance. |

The Classic theme has been used during transitional development.

Its continued availability should be evaluated separately as theme modernization progresses.

### 10.3. ThemeManager

ThemeManager coordinates application theme selection and application.

Theme management may include:

- Loading theme resources.
- Applying selected themes.
- Updating application appearance.
- Persisting theme selection.
- Restoring previously selected themes.
- Coordinating theme-dependent resources.

Theme selection should remain consistent across windows, dialogs, and workspace panes.

### 10.4. Styles and Resources

Shared visual properties should be defined through reusable styles and resources where practical.

Examples include:

- Background colors.
- Foreground colors.
- Border colors.
- Accent colors.
- Font sizes.
- Control spacing.
- Button styles.
- Navigation styles.
- Selection indicators.
- Status indicators.
- Validation indicators.

Hard-coded colors should be avoided when they prevent controls from responding correctly to theme changes.

### 10.5. Theme Resources

Theme-dependent resources should be referenced using appropriate Avalonia resource mechanisms.

Resource definitions should use descriptive names.

Resource naming should identify the intended visual purpose rather than unnecessarily binding the resource to a particular color.

For example, an error indicator resource should describe its error-related purpose rather than its current color value.

### 10.6. Appearance Preferences

Appearance preferences may include:

- Selected application theme.
- Navigation presentation.
- Navigation icon visibility.
- Processing toolbar visibility.
- Edit bar visibility.
- Edit bar presentation mode.
- Other configurable presentation options.

Appearance preferences should remain separate from wiki editing and processing preferences where practical.

### 10.7. External Component Appearance

External components may require separate theme synchronization.

Examples include:

- Monaco Editor.
- WebView2 content.
- Diff rendering.
- Article preview rendering.

Changing the Avalonia theme does not necessarily update external component appearance automatically.

Theme synchronization should be handled through the applicable integration infrastructure.

### 10.8. Theme Validation

Theme changes should be validated across:

- Primary application windows.
- Secondary windows.
- Modal dialogs.
- Workspace panes.
- DataGrid controls.
- Text inputs.
- Navigation controls.
- Context menus.
- Tooltips.
- Selection indicators.
- Disabled controls.
- Validation messages.
- External rendering components.

All supported themes should provide readable text and recognizable interactive controls.

---

## 11. Editor and External Component Integration

### 11.1. Monaco Editor

Twain uses Monaco Editor to provide modern wikitext editing capabilities.

Avalonia provides the surrounding desktop user interface and integration infrastructure.

Editor integration may include:

- Loading article text.
- Retrieving modified article text.
- Selection synchronization.
- Cursor positioning.
- Focus management.
- Find and Replace.
- Undo and Redo.
- Editor appearance.
- Communication between application and editor components.

Monaco-specific implementation and maintenance information is documented separately.

### 11.2. WebView2

WebView2 provides embedded web rendering capabilities within the current Windows application environment.

It may support functionality associated with:

- Embedded editor presentation.
- Article previews.
- Diff rendering.
- JavaScript communication.
- Web-based user interface components.

Avalonia and WebView2 have distinct platform requirements.

Avalonia's cross-platform capabilities do not remove WebView2-related platform dependencies.

### 11.3. Integration Boundaries

External rendering components should communicate with application functionality through clearly defined integration mechanisms.

Integration should consider:

- Message validation.
- Initialization state.
- Error handling.
- Resource cleanup.
- Focus management.
- Keyboard shortcut conflicts.
- Theme synchronization.
- Asynchronous communication.
- Component lifetime.

External component integration should avoid unnecessary dependencies on unrelated user interface functionality.

### 11.4. Future Cross-platform Rendering

Alternative rendering approaches may be required to support Twain on operating systems where current Windows-specific rendering components are unavailable.

Evaluation of alternative rendering technologies is managed through the cross-platform modernization workstream.

---

## 12. Threading and Asynchronous Operations

### 12.1. User Interface Thread

Avalonia user interface controls generally require interaction from the associated user interface thread.

Background operations should not directly modify controls from unsupported threads.

User interface updates should use appropriate dispatcher or synchronization mechanisms.

### 12.2. Background Operations

Potentially expensive operations should avoid unnecessarily blocking the user interface thread.

Examples include:

- Wiki API requests.
- Article list generation.
- Article processing.
- Redirect resolution.
- Wikilink analysis.
- Reference analysis.
- Custom module compilation.
- File operations.
- Configuration loading.
- Diagnostic processing.

Background execution should be selected according to the nature of the operation.

Asynchronous I/O does not necessarily require a dedicated background thread.

### 12.3. Dispatcher

Avalonia provides dispatcher infrastructure for scheduling operations on the user interface thread.

Dispatcher usage may be appropriate when:

- Updating presentation state from background operations.
- Updating user interface controls.
- Presenting dialogs following asynchronous operations.
- Synchronizing external component events.
- Restoring focus.

Excessive dispatcher usage may contribute to performance problems.

User interface updates should be consolidated where practical.

### 12.4. Cancellation

Long-running operations should support cooperative cancellation where practical.

Cancellation behavior should distinguish between:

- Cancelling an active operation.
- Stopping subsequent processing.
- Closing a progress window.
- Cancelling a pending user action.
- Shutting down the application.

Cancellation should leave the application in a consistent state.

### 12.5. Progress Reporting

Twain provides progress presentation infrastructure for applicable background operations.

Progress information may include:

- Current operation.
- Current processing status.
- Completed work.
- Total work, where known.
- Cancellation availability.
- Error information.

Progress reporting should not generate unnecessary user interface updates.

### 12.6. Exception Handling

Exceptions originating from asynchronous operations should be observed and handled appropriately.

User interface event handlers should not silently discard unexpected failures.

Error handling should provide sufficient information for troubleshooting without unnecessarily terminating the application.

---

## 13. Accessibility

### 13.1. Overview

Accessibility should be considered throughout Twain user interface development.

The application should support users with different interaction requirements, visual capabilities, and input devices.

Accessibility is an ongoing development responsibility rather than a single implementation task.

### 13.2. Visual Accessibility

User interface components should consider:

- Readable text.
- Appropriate contrast.
- Recognizable control states.
- Clear selection indicators.
- Consistent focus indicators.
- Display scaling.
- Font sizing.
- Theme compatibility.

Information should not be communicated exclusively through color.

### 13.3. Status Indicators

Status indicators should use combinations of:

- Text.
- Icons.
- Shapes.
- Tooltips.
- Accessible descriptions.
- Color where appropriate.

Red and green should not be the sole mechanisms used to distinguish success, failure, addition, removal, or other important states.

### 13.4. Keyboard Accessibility

Application functionality should be accessible through keyboard interaction where practical.

Relevant considerations include:

- Tab navigation.
- Focus order.
- Keyboard activation.
- Menu navigation.
- Dialog confirmation.
- Dialog cancellation.
- Context menu access.
- Editor navigation.
- Workspace navigation.
- Keyboard shortcuts.

Keyboard accessibility should be validated independently of pointer-based interaction.

### 13.5. Automation Properties

Avalonia supports accessibility-related automation properties.

Controls should provide meaningful accessible names and descriptions where their purpose is not otherwise apparent.

Icon-only controls should have accessible descriptions.

Tooltips alone should not be treated as a complete accessibility solution.

### 13.6. Assistive Technology

Compatibility with assistive technologies should be evaluated on supported operating systems.

Potential validation areas include:

- Screen readers.
- Keyboard-only navigation.
- High-contrast environments.
- Display magnification.
- Alternative input devices.

Accessibility support may differ between Avalonia controls and external rendering components.

---

## 14. Keyboard Shortcuts and Input Management

### 14.1. Overview

Keyboard shortcuts provide efficient access to frequently used application functionality.

Twain may receive keyboard input through multiple mechanisms, including:

- Avalonia key bindings.
- Avalonia control hotkeys.
- Window-level input handling.
- Menu shortcuts.
- Context menu shortcuts.
- Monaco Editor keyboard bindings.
- External rendering component input handling.

### 14.2. Shortcut Scope

Keyboard shortcuts should have clearly defined scopes.

| Scope | Description |
|-------|-------------|
| Global | Available throughout the application where applicable. |
| Window | Available within a particular window. |
| Workspace | Available within the primary application workspace. |
| Pane | Available within a particular workspace pane. |
| Editor | Available while the editor has the applicable focus. |
| Control | Available within an individual user interface control. |
| Dialog | Available while a particular dialog is active. |

Shortcut behavior should respect the current input focus and application state.

### 14.3. Shortcut Conflicts

Potential conflicts should be evaluated between:

- Global application shortcuts.
- Window shortcuts.
- Editor shortcuts.
- Text input controls.
- Operating system shortcuts.
- External component shortcuts.

Application shortcuts should not unexpectedly interfere with normal text editing behavior.

### 14.4. Shortcut Documentation

Implemented keyboard shortcuts should be documented in the Twain Keyboard Shortcut Map.

The shortcut map should identify:

- Shortcut action.
- Key combination.
- Applicable scope.
- Platform differences.
- Relevant limitations.

Documentation should be updated when shortcut behavior changes.

### 14.5. Future Shortcut Management

Potential future enhancements include:

- Centralized shortcut registration.
- User-configurable shortcuts.
- Shortcut conflict detection.
- Searchable shortcut documentation.
- In-application shortcut reference.
- Platform-specific shortcut mappings.
- Automatic generation of shortcut documentation.

These enhancements are subject to separate development and validation.

---

## 15. Data Presentation

### 15.1. Collection Controls

Twain uses collection-oriented controls to present structured application information.

Examples include:

- Article lists.
- Saved profiles.
- Find and Replace rules.
- Article alerts.
- Wikilink analysis results.
- Configuration options.

Collection presentation should consider the size and complexity of the underlying data.

### 15.2. DataGrid

DataGrid controls provide structured tabular presentation and editing capabilities.

Relevant considerations include:

- Column sizing.
- Column visibility.
- Sorting.
- Selection.
- Editing.
- Validation.
- Scrolling.
- Keyboard navigation.
- Large collection performance.

DataGrid configuration should avoid unnecessary fixed column widths where responsive sizing is appropriate.

### 15.3. Collection Virtualization

Large collections may require virtualization to avoid creating unnecessary user interface elements.

Virtualization behavior depends on the selected controls, templates, and layout configuration.

Performance improvements should be validated using representative collection sizes.

### 15.4. Collection Updates

Collection updates should avoid unnecessary recreation of complete data sets.

Potential approaches include:

- Incremental updates.
- Batched updates.
- Observable collections.
- Deferred presentation updates.
- Appropriate virtualization.

Selection and scroll position should be preserved where practical.

### 15.5. Sorting and Filtering

Sorting and filtering behavior should remain predictable and consistent.

User interface presentation should distinguish between:

- Changes to the underlying collection.
- Changes to the displayed collection.
- Temporary filtering.
- Permanent removal.
- Duplicate elimination.

Presentation operations should not unexpectedly modify underlying application data.

---

## 16. Configuration and State Persistence

### 16.1. Overview

Twain persists application configuration and selected user interface state.

User interface state should be separated from sensitive authentication information and unrelated application data where practical.

### 16.2. Appearance Configuration

Twain stores appearance-related configuration separately from applicable wiki editing configuration.

Appearance configuration may include:

- Theme selection.
- Navigation presentation.
- Toolbar visibility.
- Edit bar presentation.
- Other user interface preferences.

Current configuration paths and storage formats should be verified against the applicable implementation.

### 16.3. Workspace Configuration

Persisted workspace configuration may include:

- Pane visibility.
- Pane position.
- Pane dimensions.
- Pinned state.
- Locked state.
- Selected workspace layout.

Workspace configuration should support reasonable defaults when stored information is unavailable or invalid.

### 16.4. Window Configuration

Future or existing window configuration may include:

- Window dimensions.
- Window position.
- Maximized state.
- Display selection.
- User-adjusted layout information.

Restored window positions should be validated against available displays.

A window should not become inaccessible because a previously used monitor is no longer connected.

### 16.5. Configuration Compatibility

Configuration changes should consider:

- Backward compatibility.
- Missing properties.
- Obsolete properties.
- Invalid values.
- Configuration schema changes.
- Default values.
- Recovery from damaged configuration files.

Configuration failures should not unnecessarily prevent application startup.

---

## 17. Cross-platform Considerations

### 17.1. Avalonia Platform Support

Avalonia supports desktop application development across multiple operating systems.

Twain's intended long-term desktop platforms include:

- Windows.
- macOS.
- Linux.

Avalonia provides an important foundation for this objective.

### 17.2. Current Platform Limitations

The current Twain application continues to have Windows-specific dependencies and implementation considerations.

Potential areas requiring platform-specific review include:

- WebView2.
- Credential storage.
- Windows Registry compatibility.
- Native window integration.
- Operating system notifications.
- System sounds.
- Clipboard behavior.
- File dialogs.
- External application launching.
- Application packaging.
- Installation and updating.
- Target framework configuration.

The presence of Avalonia does not establish that these components are portable.

### 17.3. Platform Abstractions

Platform-specific functionality should be isolated behind suitable interfaces where practical.

Potential abstraction areas include:

- Credential storage.
- File system integration.
- Clipboard services.
- Notifications.
- External application launching.
- Embedded rendering.
- Application lifecycle.
- Platform-specific configuration.

Platform abstractions should be introduced according to actual application requirements rather than speculative complexity.

### 17.4. Platform-specific User Interface Behavior

User interface behavior may differ between operating systems.

Relevant considerations include:

- Keyboard modifiers.
- Window decorations.
- Menu conventions.
- File selection dialogs.
- Font availability.
- Display scaling.
- Pointer behavior.
- Touchpad behavior.
- Accessibility services.
- Multiple monitor management.

Platform-specific behavior should be documented and validated before declaring support.

### 17.5. Cross-platform Migration

Cross-platform target framework migration and replacement of remaining Windows-specific dependencies are managed through separate development workstreams.

This document establishes the user interface architectural direction without requiring those workstreams to be completed.

---

## 18. Performance and Resource Management

### 18.1. User Interface Responsiveness

The Twain user interface should remain responsive during normal application operations.

Potential sources of user interface delays include:

- Synchronous operations on the user interface thread.
- Expensive data binding operations.
- Excessive property change notifications.
- Large collection updates.
- Frequent layout recalculation.
- Complex control templates.
- External rendering communication.
- Unnecessary control recreation.
- Repeated theme resource evaluation.

Performance issues should be investigated using measurable evidence.

### 18.2. Application Startup Performance

Startup performance may be affected by:

- Avalonia initialization.
- Theme resource loading.
- Window creation.
- Service initialization.
- Configuration loading.
- External rendering initialization.
- Dependency loading.
- Initial workspace creation.

Startup measurements should distinguish between framework initialization and application-specific initialization.

### 18.3. Rendering Performance

Rendering performance should be evaluated for representative application usage.

Relevant areas include:

- Editor scrolling.
- Touchpad interaction.
- Workspace resizing.
- Large article lists.
- DataGrid scrolling.
- Theme changes.
- Window resizing.
- External rendering components.

Observed rendering issues should not automatically be attributed to Avalonia without investigation.

### 18.4. Event Subscription Management

Long-lived event subscriptions may retain references to windows, views, or view models.

Event subscriptions should be released when no longer required.

Particular attention should be given to:

- Static events.
- Application-wide services.
- External rendering events.
- Background operation events.
- Repeatedly opened windows.
- Workspace pane lifecycle events.

### 18.5. Resource Disposal

Components that own disposable resources should release those resources when their lifetime ends.

Potential resources include:

- External rendering components.
- Cancellation token sources.
- Timers.
- Streams.
- Native resources.
- Background operation resources.

Resource ownership should be clearly defined.

### 18.6. Performance Investigation

Relevant performance measurements may include:

- Application startup duration.
- Initial window presentation duration.
- Workspace initialization duration.
- Window opening duration.
- Article list rendering duration.
- Editor interaction latency.
- Theme switching duration.
- Memory consumption.
- User interface thread utilization.
- Resource retention after closing windows.

Performance investigation and optimization are managed through the dedicated Twain performance workstream.

---

## 19. Diagnostics and Error Handling

### 19.1. User Interface Diagnostics

User interface diagnostics may assist with identifying:

- Binding errors.
- Invalid resource references.
- Layout problems.
- Control initialization failures.
- Threading violations.
- Window lifecycle issues.
- Rendering problems.
- Unexpected event behavior.

Diagnostic information should be sufficient to support troubleshooting without unnecessarily exposing sensitive user information.

### 19.2. Avalonia Developer Tools

Avalonia provides development-time diagnostic capabilities.

Depending on the installed packages and application configuration, these capabilities may assist with:

- Inspecting visual trees.
- Inspecting logical trees.
- Reviewing control properties.
- Investigating styles.
- Investigating resources.
- Troubleshooting layout behavior.

Development diagnostic tools should not be assumed to be enabled in production distributions.

### 19.3. Binding Errors

Binding errors should be investigated rather than ignored.

Common causes include:

- Incorrect binding paths.
- Incorrect data context.
- Missing properties.
- Invalid property types.
- Incorrect binding modes.
- Missing property change notifications.
- Unexpected null values.

Compiled bindings may assist with identifying certain binding problems during development.

### 19.4. Application Error Presentation

Twain provides application error presentation infrastructure.

Error information should distinguish between:

- User interface initialization failures.
- Application processing failures.
- Configuration failures.
- External component failures.
- Network failures.
- Unexpected runtime exceptions.

Where appropriate, users should be provided with actionable error information and access to relevant diagnostics.

---

## 20. Build and Distribution

### 20.1. Build Integration

Avalonia dependencies are restored through the normal NuGet package restoration process.

Avalonia-related projects should build successfully through:

- Visual Studio.
- The .NET command-line interface.
- GitHub Actions.
- Supported Twain build configurations.

AXAML compilation and resource generation are part of the applicable build process.

### 20.2. Application Resources

Application resources required by Avalonia must be included in the published distribution.

Resources may include:

- Compiled AXAML.
- Theme resources.
- Styles.
- Icons.
- Images.
- Fonts.
- Native platform dependencies.
- External component resources.

Resource availability should be validated in published application builds.

### 20.3. Runtime Distribution

Avalonia assemblies and required platform dependencies must be available within the applicable Twain distribution.

Distribution validation should consider:

- Self-contained deployment.
- Framework-dependent deployment, where applicable.
- Single-file deployment.
- Native dependency resolution.
- Application resource loading.
- Theme initialization.
- External rendering initialization.
- Installation and updating.

### 20.4. Published Application Verification

Successful execution within Visual Studio does not guarantee successful execution of a published or installed application.

Published builds should be tested independently.

Particular attention should be given to:

- Application startup.
- Theme loading.
- Window creation.
- Native dependency loading.
- External rendering.
- Configuration persistence.
- Application shutdown.

### 20.5. Distribution Size

Avalonia and its associated dependencies contribute to the overall application distribution size.

Dependency removal, trimming, or other size optimization must not compromise required user interface functionality.

Published application size optimization is managed through a separate development workstream.

---

## 21. Upgrade Procedure

Avalonia dependency upgrades should be performed incrementally and independently of unrelated architectural changes where practical.

### 21.1. Pre-upgrade Review

Before upgrading:

1. Identify the currently installed Avalonia package versions.
2. Review upstream release notes.
3. Review known issues and breaking changes.
4. Review supported target frameworks.
5. Review platform compatibility.
6. Review changes to controls and styling.
7. Review changes to data binding behavior.
8. Review changes to resource handling.
9. Review applicable security advisories.
10. Review licensing and third-party notices.
11. Establish a known working build and test baseline.

### 21.2. Dependency Update

1. Update applicable Avalonia package references.
2. Ensure related package versions remain compatible.
3. Restore NuGet packages.
4. Review direct and transitive dependency changes.
5. Rebuild the Twain solution.
6. Resolve AXAML compilation errors.
7. Resolve C# compilation errors.
8. Review new compiler warnings.
9. Review binding diagnostics.
10. Run the automated test suite.

### 21.3. Functional Validation

After updating Avalonia:

1. Start the application.
2. Verify the primary application window.
3. Verify workspace pane presentation.
4. Verify application navigation.
5. Verify article list generation and presentation.
6. Verify editor initialization.
7. Verify article processing controls.
8. Verify article diff presentation.
9. Verify Preferences.
10. Verify profile selection and configuration.
11. Verify Find and Replace.
12. Verify custom module interfaces.
13. Verify secondary windows and dialogs.
14. Verify context menus.
15. Verify keyboard navigation.
16. Verify implemented keyboard shortcuts.
17. Verify all supported themes.
18. Verify application configuration persistence.
19. Verify background operation progress and cancellation.
20. Verify application shutdown.
21. Verify the published application.
22. Verify the installed application.

### 21.4. Completion

After successful validation:

- Update relevant documentation.
- Update applicable third-party notices.
- Record the dependency upgrade in release documentation.
- Commit dependency changes separately where practical.
- Retain the ability to revert the upgrade if regressions are identified.

---

## 22. Regression Testing

### 22.1. Automated Testing

User interface-related automated testing should focus on behavior that can be validated reliably.

Potential test areas include:

| Test Area | Expected Result |
|-----------|-----------------|
| ViewModel initialization | Presentation state is initialized correctly. |
| Property change notifications | Relevant state changes notify the user interface. |
| Command availability | Commands are enabled or disabled appropriately. |
| Preference persistence | User interface preferences are retained correctly. |
| Theme selection | The selected theme is persisted and restored. |
| Workspace state | Applicable workspace configuration is retained. |
| Collection management | Presentation collections reflect expected changes. |
| Input validation | Invalid user input is handled appropriately. |
| Cancellation | Supported operations respond correctly to cancellation. |
| Error handling | Relevant failures are reported appropriately. |
| Dialog results | Confirmation and cancellation results are handled correctly. |

This table describes desired regression coverage and does not imply that every listed test is currently implemented.

### 22.2. User Interface Testing

Avalonia provides infrastructure that may support automated or headless user interface testing.

Potential future testing approaches include:

- Headless control testing.
- View initialization testing.
- Data binding validation.
- Command interaction testing.
- Keyboard interaction testing.
- Automated application interaction.
- Visual regression testing.

The suitability of each approach should be evaluated against test reliability and maintenance requirements.

### 22.3. Manual Validation Checklist

The following checklist should be used when changes materially affect Avalonia or Twain user interface infrastructure.

- [ ] The Twain solution builds successfully.
- [ ] All automated tests pass.
- [ ] The application starts successfully.
- [ ] The primary application window displays correctly.
- [ ] Workspace panes display correctly.
- [ ] Navigation controls operate correctly.
- [ ] The article editor initializes successfully.
- [ ] Article text loads and displays correctly.
- [ ] Article lists display and update correctly.
- [ ] Diff presentation operates correctly.
- [ ] Article processing controls operate correctly.
- [ ] Preferences load and save correctly.
- [ ] Profile selection operates correctly.
- [ ] Find and Replace operates correctly.
- [ ] Custom module interfaces operate correctly.
- [ ] Secondary windows open and close correctly.
- [ ] Dialog confirmation and cancellation operate correctly.
- [ ] Context menus operate correctly.
- [ ] Keyboard navigation operates correctly.
- [ ] Implemented keyboard shortcuts operate correctly.
- [ ] Focus is restored appropriately.
- [ ] Supported themes display correctly.
- [ ] Theme selection persists.
- [ ] Window resizing operates correctly.
- [ ] Display scaling remains usable.
- [ ] Large collections remain usable.
- [ ] Progress reporting operates correctly.
- [ ] Cancellation operates correctly.
- [ ] Error presentation operates correctly.
- [ ] Application shutdown operates correctly.
- [ ] The published application operates correctly.
- [ ] The installed application operates correctly.
- [ ] No unrelated functionality has regressed.

---

## 23. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Application fails to start. | Initialization or dependency failure. | Review startup diagnostics and application hosting. |
| AXAML fails to compile. | Invalid markup or incompatible control properties. | Review AXAML compiler diagnostics. |
| A control displays no data. | Incorrect binding or data context. | Review binding paths and ViewModel state. |
| A control does not update. | Missing property change notification. | Review observable properties and collection behavior. |
| A command is unexpectedly disabled. | Incorrect command availability state. | Review command conditions and state notifications. |
| A theme does not apply correctly. | Missing or overridden resources. | Review ThemeManager and resource definitions. |
| Text is unreadable in a theme. | Incorrect foreground or background resources. | Review theme-dependent styling. |
| A window is too small for its content. | Fixed dimensions or incorrect layout behavior. | Review sizing constraints and layout containers. |
| A dialog opens behind another window. | Incorrect window ownership or activation. | Review dialog presentation and owner configuration. |
| Keyboard shortcuts do not operate. | Focus or input handling conflicts. | Review shortcut scope and external component bindings. |
| The interface becomes unresponsive. | Blocking operations on the user interface thread. | Review asynchronous execution and dispatcher usage. |
| Scrolling is slow or irregular. | Rendering, layout, virtualization, or external component behavior. | Measure and isolate the affected component. |
| Memory usage increases after opening windows. | Retained references or event subscriptions. | Review window lifetime and resource disposal. |
| Configuration changes are not retained. | Persistence or state synchronization failure. | Review configuration storage and restoration. |
| Functionality works in Visual Studio but not in a published build. | Resource or native dependency differences. | Review publishing configuration and runtime diagnostics. |
| A window is inaccessible after changing monitors. | Invalid restored window position. | Review display bounds and window restoration. |

Troubleshooting should distinguish Avalonia framework behavior from Twain application logic and external component behavior.

---

## 24. Known Limitations

Current limitations and architectural considerations include:

- Twain continues to have Windows-specific dependencies.
- Cross-platform compatibility requires additional development and validation.
- External rendering components have separate platform requirements.
- User interface modernization remains incremental.
- Workspace customization capabilities continue to evolve.
- Keyboard shortcut management requires further standardization.
- Accessibility requires continued review and validation.
- Theme consistency requires ongoing maintenance.
- Large collection performance requires representative testing.
- Automated user interface regression coverage requires further evaluation.
- Application performance requires dedicated investigation.

These limitations should be reviewed as the application evolves.

---

## 25. Future Improvements

The following improvements may be considered during future development cycles.

| ID | Improvement |
|----|-------------|
| AVA-01 | Continue separation of presentation logic from core application functionality. |
| AVA-02 | Improve consistency of ViewModel implementation. |
| AVA-03 | Review opportunities for compiled data bindings. |
| AVA-04 | Standardize reusable control styles and theme resources. |
| AVA-05 | Complete the intended Legacy, Modern Light, and Modern Dark theme collection. |
| AVA-06 | Improve responsive window and dialog layouts. |
| AVA-07 | Expand workspace pane customization. |
| AVA-08 | Evaluate detachable workspace panes. |
| AVA-09 | Evaluate multiple monitor workspace support. |
| AVA-10 | Improve workspace layout persistence and recovery. |
| AVA-11 | Evaluate reusable workspace profiles. |
| AVA-12 | Standardize window ownership and dialog presentation. |
| AVA-13 | Improve keyboard navigation and focus management. |
| AVA-14 | Evaluate centralized keyboard shortcut registration. |
| AVA-15 | Implement an in-application keyboard shortcut reference. |
| AVA-16 | Evaluate user-configurable keyboard shortcuts. |
| AVA-17 | Expand accessibility validation. |
| AVA-18 | Review automation properties and accessible control descriptions. |
| AVA-19 | Improve collection virtualization where appropriate. |
| AVA-20 | Standardize progress and cancellation presentation. |
| AVA-21 | Improve user interface diagnostic information. |
| AVA-22 | Evaluate headless Avalonia testing. |
| AVA-23 | Evaluate automated user interface regression testing. |
| AVA-24 | Improve external component theme synchronization. |
| AVA-25 | Review window lifecycle and event subscription management. |
| AVA-26 | Improve window position restoration across display configurations. |
| AVA-27 | Improve display scaling and high-DPI validation. |
| AVA-28 | Review localization readiness. |
| AVA-29 | Standardize icon usage and accessible icon descriptions. |
| AVA-30 | Validate user interface behavior across supported operating systems as platform support expands. |

These identifiers are local documentation references and do not replace the project's formal development task register.

Implementation is subject to development priorities, architectural review, and compatibility requirements.

The following related areas remain separate development workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Registry and legacy profile migration.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Monaco Editor modernization.
- Workspace modernization.
- Notification infrastructure.
- Keyboard shortcut management.

---

## 26. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
- Code Health Assessment.
- Developer and Contributor Guide.
- Keyboard Shortcut Map.
- User Guide.
- Build, Packaging, and Release Procedures.
- Troubleshooting and Diagnostics Guide.
- Documentation Standards and Templates.

Related development documentation:

- [Monaco Editor](Monaco.md)
- [Roslyn](Roslyn.md)

External documentation:

- [Avalonia Website](https://avaloniaui.net/)
- [Avalonia GitHub Repository](https://github.com/AvaloniaUI/Avalonia)
- [Avalonia Releases](https://github.com/AvaloniaUI/Avalonia/releases)
- [Avalonia Documentation](https://docs.avaloniaui.net/)
- [Avalonia NuGet Package](https://www.nuget.org/packages/Avalonia)
- [Avalonia Desktop NuGet Package](https://www.nuget.org/packages/Avalonia.Desktop)
- [Avalonia DataGrid NuGet Package](https://www.nuget.org/packages/Avalonia.Controls.DataGrid)
- [Avalonia Fluent Theme NuGet Package](https://www.nuget.org/packages/Avalonia.Themes.Fluent)
- [Avalonia License](https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md)

---

## 27. Document Maintenance

This document should be reviewed whenever changes materially affect Twain's Avalonia integration or user interface architecture.

Relevant changes include:

- Avalonia dependency upgrades.
- Application hosting changes.
- User interface architecture changes.
- Workspace architecture changes.
- Theme infrastructure changes.
- Window and dialog behavior changes.
- Data binding changes.
- External rendering integration changes.
- Accessibility improvements.
- Keyboard shortcut changes.
- Configuration persistence changes.
- Target framework changes.
- Platform compatibility changes.
- Build or deployment configuration changes.
- User interface testing infrastructure changes.

The document should distinguish implemented functionality from proposed or planned improvements.

Historical information should be retained where it provides useful migration or compatibility context.

### 27.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial Avalonia development documentation following user interface modernization and legacy repository cleanup. |
