
# .NET

## 1. Overview

Twain uses Microsoft .NET as its principal
application development and execution platform.

.NET provides the foundation for Twain's
application architecture, programming languages,
runtime services, dependency management,
automated testing, and application distribution.

Twain currently targets .NET 10.

The principal objectives of using modern .NET
within Twain include:

- Long-term application maintainability.
- Modern programming language support.
- Improved application reliability.
- Improved asynchronous processing.
- Improved dependency management.
- Improved application security.
- Cross-platform development opportunities.
- Modern application distribution.
- Improved automated testing.
- Improved development tooling.
- Reduced dependence on legacy technologies.
- Incremental architectural modernization.

The adoption of modern .NET provides a
foundation for continued development rather
than representing the completion of Twain's
modernization.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Technology | Microsoft .NET |
| Provider | Microsoft and the .NET community |
| Current Target | .NET 10 |
| Release Category | Long-Term Support (LTS) |
| Previous Target | .NET 8 |
| Historical Target | .NET Framework |
| Primary Language | C# |
| Additional Language | Visual Basic |
| Development Environment | Visual Studio 2026 |
| Project Format | SDK-style projects |
| Package Management | NuGet |
| User Interface | Avalonia |
| Testing Framework | NUnit |
| Dynamic Compilation | Roslyn |
| Versioning | Nerdbank.GitVersioning |
| Distribution | Velopack |
| Continuous Integration | GitHub Actions |
| Current Distribution Target | Windows x64 |
| Website | https://dotnet.microsoft.com/ |
| Documentation | https://learn.microsoft.com/dotnet/ |
| Runtime Repository | https://github.com/dotnet/runtime |
| SDK Repository | https://github.com/dotnet/sdk |

Exact SDK versions, runtime versions, language
versions, and project target frameworks are
maintained in the applicable repository
configuration files.

### 2.1. Principal Components

| Component | Responsibility |
|-----------|----------------|
| .NET Runtime | Executes managed application code. |
| Common Language Runtime | Provides managed execution services. |
| Base Class Library | Provides fundamental application APIs. |
| .NET SDK | Provides development, build, test, and publishing tools. |
| C# | Provides Twain's principal implementation language. |
| Visual Basic | Supports applicable custom module functionality. |
| Roslyn | Provides compilation and code analysis infrastructure. |
| MSBuild | Provides project and solution build infrastructure. |
| NuGet | Provides package dependency management. |
| .NET CLI | Provides command-line development operations. |
| Garbage Collector | Manages eligible managed memory allocations. |
| JIT Compiler | Compiles applicable intermediate language into native code. |

---

## 3. Licensing

.NET is an open-source development platform.

Many principal .NET components are distributed
under the MIT License.

Individual components, runtime distributions,
native dependencies, and third-party packages
may have additional licensing requirements.

Relevant considerations include:

- .NET runtime licensing.
- .NET SDK licensing.
- Redistributable runtime components.
- Third-party NuGet package licensing.
- Native dependency licensing.
- Embedded application resource licensing.
- Required third-party notices.
- Application distribution requirements.

Twain's use of .NET does not change its
existing application licensing or historical
AutoWikiBrowser attribution obligations.

Relevant licensing information is available at:

https://github.com/dotnet/runtime/blob/main/LICENSE.TXT

https://github.com/dotnet/runtime/blob/main/THIRD-PARTY-NOTICES.TXT

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Origins

Twain originated from the AutoWikiBrowser
codebase.

The historical application was developed
using technologies associated with the
traditional Windows desktop development
environment.

These technologies included:

- .NET Framework.
- Windows Forms.
- Windows-specific application APIs.
- Windows Registry configuration.
- CodeDOM compilation.
- Traditional project configurations.
- Legacy threading mechanisms.
- Legacy networking mechanisms.
- Windows-specific plugin infrastructure.

These technologies supported the original
application but introduced limitations for
continued modernization.

### 4.2. Modernization Objectives

The modernization of Twain established
several principal objectives:

- Migrate to supported .NET releases.
- Reduce dependence on obsolete APIs.
- Adopt modern project configurations.
- Improve application architecture.
- Improve asynchronous processing.
- Improve automated regression testing.
- Improve dependency management.
- Separate application logic from presentation.
- Establish cross-platform development foundations.
- Improve application distribution.
- Preserve existing application functionality.

### 4.3. Migration to .NET 8

The migration to .NET 8 established an
initial modern .NET application baseline.

This migration supported subsequent work
involving:

- SDK-style project configurations.
- Modern dependency restoration.
- Modern compilation infrastructure.
- Updated application APIs.
- Automated regression testing.
- Legacy dependency investigation.
- Incremental architectural improvements.

The .NET 8 migration represents an important
historical modernization milestone.

### 4.4. Migration to .NET 10

Twain subsequently migrated to .NET 10.

The migration established a more recent
Long-Term Support development baseline.

The .NET 10 environment supports continued
development involving:

- Modern C# language capabilities.
- Modern runtime improvements.
- Updated development tooling.
- Updated dependency compatibility.
- Avalonia presentation infrastructure.
- Roslyn compilation infrastructure.
- NUnit automated testing.
- Modern publishing and distribution.

### 4.5. Historical Technology Retention

Historical technology references may remain
within:

- Source code attribution.
- Compatibility implementations.
- Migration documentation.
- Historical development records.
- Legacy configuration migration.
- Existing regression tests.

Historical references should not be removed
solely because the associated technology is
no longer preferred.

Remaining legacy dependencies should be
evaluated through their applicable
modernization workstreams.

---

## 5. .NET Release Lifecycle

### 5.1. Overview

.NET releases follow a defined Microsoft
support lifecycle.

The lifecycle includes Long-Term Support
and Standard-Term Support releases.

Twain should maintain an appropriately
supported development and runtime baseline.

### 5.2. Long-Term Support

Long-Term Support releases provide an
extended support period relative to
Standard-Term Support releases.

Potential advantages include:

- Longer maintenance periods.
- Reduced frequency of major framework migrations.
- Predictable security servicing.
- Improved development baseline stability.
- Additional time for dependency compatibility.
- Reduced release infrastructure disruption.

Twain currently uses a Long-Term Support
release of .NET.

### 5.3. Standard-Term Support

Standard-Term Support releases may provide
access to newer platform capabilities before
the next Long-Term Support release.

Adoption should consider:

- Support lifecycle.
- Dependency compatibility.
- Development tooling compatibility.
- Application distribution requirements.
- Migration effort.
- Security requirements.
- Expected technical benefits.

Twain should not automatically adopt every
major .NET release.

### 5.4. Framework Release History

| Framework | Twain Status |
|-----------|--------------|
| .NET Framework | Historical application foundation. |
| .NET 8 | Previous modernization baseline. |
| .NET 9 | Not an established Twain production baseline. |
| .NET 10 | Current development baseline. |
| Future .NET Releases | Subject to technical evaluation. |

### 5.5. Servicing Updates

Servicing updates may include:

- Security corrections.
- Runtime reliability improvements.
- SDK corrections.
- Compiler corrections.
- Performance improvements.
- Compatibility corrections.

Servicing updates should be reviewed and
adopted according to their applicability
and risk.

### 5.6. Support Lifecycle Review

The authoritative .NET support lifecycle
is maintained by Microsoft.

https://dotnet.microsoft.com/platform/support/policy/dotnet-core

Support dates should be reviewed periodically
rather than duplicated throughout Twain's
documentation.

---

## 6. Twain Solution Architecture

### 6.1. Principal Projects

Twain uses multiple projects to separate
application responsibilities.

| Project | Principal Responsibility |
|---------|--------------------------|
| Twain.Core | Core application logic, MediaWiki communication, parsing, and article processing. |
| Twain.CustomModules | Custom module compilation and execution infrastructure. |
| Twain.Desktop | Desktop application hosting and initialization. |
| Twain.Diagnostics | Diagnostic infrastructure and troubleshooting support. |
| Twain.Tests | Automated regression testing. |
| Twain.UI | Avalonia presentation, workspace management, and user interaction. |

The repository solution and project files
remain authoritative for actual project
references and configurations.

### 6.2. Separation of Responsibilities

Project organization should support:

- Separation of presentation and application logic.
- Independent testing of core functionality.
- Reduced platform-specific coupling.
- Improved dependency management.
- Improved code maintainability.
- Improved architectural clarity.
- Incremental cross-platform modernization.

### 6.3. Core Application Logic

Core application logic should remain
independent of desktop presentation
technology where practical.

Examples include:

- Wikitext parsing.
- Reference analysis.
- General Fixes.
- Article Alerts.
- Wikilink analysis.
- Redirect resolution.
- MediaWiki API models.
- List provider processing.
- Configuration models.
- Editing session management.

### 6.4. Presentation Logic

Presentation-specific responsibilities
should generally remain within the
appropriate presentation projects.

Examples include:

- Windows and dialogs.
- Views.
- View models.
- User interface commands.
- Visual resources.
- Themes.
- Workspace presentation.
- User interaction.
- Embedded editor presentation.

### 6.5. Platform-specific Infrastructure

Operating system-specific functionality
should be isolated where practical.

Examples include:

- Credential storage.
- Native browser hosting.
- Operating system notifications.
- Native file dialogs.
- Clipboard integration.
- Installation infrastructure.
- Application update infrastructure.
- Operating system-specific configuration migration.

Platform-specific requirements should not
unnecessarily propagate throughout
platform-independent application logic.

---

## 7. SDK-style Projects

### 7.1. Overview

Twain uses modern SDK-style .NET project
configurations.

SDK-style projects provide a simplified
approach to:

- Source file inclusion.
- Dependency references.
- Framework targeting.
- Build configuration.
- Resource inclusion.
- Package restoration.
- Application publishing.

### 7.2. Project Files

.NET project configuration is maintained
within applicable project files.

C# project files generally use the
following extension:

    .csproj

Visual Basic project files generally use:

    .vbproj

### 7.3. Illustrative Project Configuration

The following example demonstrates a
basic SDK-style C# library project.

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
```

This example does not represent an
authoritative Twain project configuration.

### 7.4. Shared Build Configuration

.NET supports shared configuration
through files such as:

- Directory.Build.props.
- Directory.Build.targets.
- Directory.Packages.props.
- global.json.
- NuGet.config.
- .editorconfig.

These mechanisms may support consistent
configuration across multiple projects.

Their use within Twain should be
documented according to the actual
repository configuration.

### 7.5. Project References

Project references should reflect
appropriate architectural dependencies.

Project references should avoid:

- Circular dependencies.
- Unnecessary presentation dependencies.
- Unnecessary platform-specific dependencies.
- Duplicate responsibilities.
- Unnecessary coupling between unrelated components.

---

## 8. Target Frameworks

### 8.1. Overview

A Target Framework Moniker identifies
the framework against which a project
is compiled.

The selected target framework determines
the applicable API surface and framework
compatibility requirements.

### 8.2. Framework Examples

| Target Framework | Description |
|------------------|-------------|
| net8.0 | General-purpose .NET 8 target. |
| net10.0 | General-purpose .NET 10 target. |
| net10.0-windows | Windows-specific .NET 10 target. |
| netstandard2.0 | .NET Standard 2.0 library compatibility target. |
| net48 | Historical .NET Framework 4.8 target. |

These examples describe framework
identifiers rather than an inventory
of Twain's current project targets.

### 8.3. Platform-independent Targets

Platform-independent target frameworks
should be preferred for components
that do not require platform-specific
APIs.

Potential benefits include:

- Improved portability.
- Improved test portability.
- Reduced platform coupling.
- Improved dependency compatibility.
- Simplified future platform expansion.

### 8.4. Windows-specific Targets

Windows-specific target frameworks may
remain necessary for components that
require Windows APIs or dependencies.

Examples may include:

- Windows Credential Manager.
- WebView2 integration.
- Legacy Windows configuration migration.
- Windows-specific compatibility functionality.

### 8.5. Multi-targeting

.NET supports compiling a project
against multiple target frameworks.

An illustrative configuration is:

```xml
<PropertyGroup>
  <TargetFrameworks>
    net10.0;net10.0-windows
  </TargetFrameworks>
</PropertyGroup>
```

Multi-targeting may be useful when
different implementations or API
surfaces are required.

It should not be introduced without
a demonstrated architectural or
compatibility requirement.

### 8.6. Target Framework Migration

Cross-platform target framework
migration remains a separate Twain
development workstream.

The objective is to remove unnecessary
platform restrictions incrementally
without introducing regressions or
reducing existing functionality.

---

## 9. Runtime Identifiers

### 9.1. Overview

A Runtime Identifier identifies the
operating system and architecture
associated with applicable runtime
assets and application publishing.

### 9.2. Common Runtime Identifiers

| Runtime Identifier | Platform |
|--------------------|----------|
| win-x64 | Windows x64 |
| win-arm64 | Windows ARM64 |
| linux-x64 | Linux x64 |
| linux-arm64 | Linux ARM64 |
| osx-x64 | macOS Intel x64 |
| osx-arm64 | macOS Apple Silicon |

Twain's current principal distribution
target is Windows x64.

Other runtime identifiers represent
potential future distribution targets.

### 9.3. Target Framework Distinction

Target frameworks and runtime
identifiers represent different
configuration responsibilities.

A target framework identifies the
framework API surface.

A runtime identifier identifies the
applicable runtime platform and
architecture.

A platform-independent target framework
does not independently guarantee that
an application can execute on every
operating system.

### 9.4. Runtime-specific Dependencies

Runtime-specific dependencies may
include:

- Native libraries.
- Browser integration components.
- Operating system integration components.
- Platform-specific graphics libraries.
- Installation infrastructure.
- Application update infrastructure.

Each supported runtime configuration
requires appropriate validation.

---

## 10. C# Development

### 10.1. Overview

C# is Twain's principal application
implementation language.

Modern C# provides capabilities
that support improved application
maintainability and reliability.

### 10.2. Relevant Language Features

| Feature | Potential Benefit |
|---------|-------------------|
| Nullable Reference Types | Improved identification of potential null-related defects. |
| Pattern Matching | Improved conditional logic and type handling. |
| Records | Concise representation of suitable data models. |
| File-scoped Namespaces | Reduced unnecessary source indentation. |
| Global Using Directives | Reduced repetitive namespace declarations. |
| Collection Expressions | Concise collection initialization. |
| Async and Await | Improved asynchronous programming. |
| Using Declarations | Simplified deterministic resource disposal. |
| Switch Expressions | Concise conditional value selection. |
| Init-only Properties | Improved control of object initialization. |
| Required Members | Improved initialization requirements. |
| Generic Types | Improved reusable and type-safe functionality. |

Language features should be selected
according to their suitability rather
than adopted solely because they
are available.

### 10.3. Language Version

.NET 10 supports C# 14.

The actual language version used
by individual Twain projects and
custom module compilation is
determined by applicable compiler
and project configuration.

### 10.4. Source Code Modernization

Legacy C# implementations may be
modernized incrementally where
doing so provides meaningful benefits.

Potential modernization objectives
include:

- Improved readability.
- Improved type safety.
- Reduced unnecessary complexity.
- Improved null handling.
- Improved resource management.
- Improved asynchronous behavior.
- Improved testability.

Large-scale syntax-only changes
should generally remain separate
from functional corrections.

### 10.5. Coding Consistency

Source code should follow Twain's
established coding conventions.

Relevant considerations include:

- Descriptive naming.
- Clear responsibility boundaries.
- Appropriate documentation.
- Consistent formatting.
- Appropriate exception handling.
- Appropriate validation.
- Testable implementation.
- Avoidance of unnecessary complexity.

---

## 11. Visual Basic Support

### 11.1. Overview

Twain supports Visual Basic through
its custom module infrastructure.

Visual Basic support preserves
compatibility with users who develop
custom modules using that language.

### 11.2. Compilation

Visual Basic custom modules use
Roslyn-based compilation infrastructure.

Relevant responsibilities include:

- Source code preparation.
- Compilation reference resolution.
- Syntax analysis.
- Compilation.
- Diagnostic reporting.
- Dynamic assembly generation.
- Custom module execution.

### 11.3. Language Compatibility

Visual Basic language compatibility
should be evaluated independently
from C# language compatibility.

The language capabilities available
to custom modules depend on the
configured Roslyn compiler and
compilation options.

### 11.4. Future Development

Potential improvements include:

- Visual Basic expression evaluation.
- Improved compilation diagnostics.
- Improved custom module documentation.
- Improved language-specific examples.
- Expanded regression testing.

Additional information is available in:

[Roslyn.md](Roslyn.md)

---

## 12. Managed Execution

### 12.1. Overview

.NET provides a managed execution
environment for application code.

Managed execution services include:

- Memory management.
- Garbage collection.
- Exception handling.
- Type safety.
- Assembly loading.
- Threading.
- Runtime compilation.
- Runtime diagnostics.

### 12.2. Intermediate Language

.NET compilation generally produces
Common Intermediate Language and
associated assembly metadata.

The runtime uses this information
to execute application code.

### 12.3. Just-in-Time Compilation

Just-in-Time compilation translates
applicable intermediate language
into native machine code during
application execution.

Runtime compilation may affect:

- Application startup.
- Initial method execution.
- Custom module initialization.
- Runtime optimization.
- Memory consumption.

### 12.4. Runtime Optimization

.NET provides runtime optimization
capabilities that may include:

- Tiered compilation.
- Profile-guided optimization.
- Improved garbage collection.
- Runtime library optimizations.
- Architecture-specific optimizations.

Runtime optimization should generally
remain under the platform's default
management unless measurements
demonstrate a need for configuration
changes.

---

## 13. Memory Management

### 13.1. Overview

.NET provides automatic management
of eligible managed memory through
garbage collection.

Automatic memory management does
not eliminate the need for appropriate
application resource management.

### 13.2. Garbage Collection

Garbage collection identifies
managed objects that are no longer
reachable and may reclaim their
associated memory.

Garbage collection behavior may
be influenced by:

- Allocation frequency.
- Object lifetime.
- Object size.
- Application workload.
- Runtime configuration.
- Available memory.

### 13.3. Managed Memory Considerations

Potential Twain memory considerations
include:

- Large article text values.
- Repeated string allocations.
- Large article lists.
- Wikitext parsing results.
- Reference analysis results.
- Wikilink analysis results.
- Regular expression processing.
- Cached wiki information.
- Custom module assemblies.
- Editor document synchronization.
- Diagnostic information.

### 13.4. Large Object Allocations

Large managed allocations may
require additional investigation
when they occur frequently.

Potential sources include:

- Large strings.
- Large arrays.
- Serialized API responses.
- Large article collections.
- Generated difference information.
- Large temporary processing buffers.

Allocation optimization should be
guided by measured application
behavior.

### 13.5. Memory Retention

Objects may remain in memory
because they continue to be
referenced by:

- Application state.
- Static collections.
- Event subscriptions.
- Caches.
- Active tasks.
- Timers.
- View models.
- Loaded assemblies.

Memory retention should be
investigated before being classified
as a memory leak.

### 13.6. Explicit Garbage Collection

Explicit garbage collection should
not generally be used as a substitute
for correcting unnecessary object
retention or allocation behavior.

Changes to garbage collection
configuration should be supported
by appropriate measurements.

---

## 14. Resource Management

### 14.1. Overview

Some application resources require
deterministic release even when
managed memory is collected
automatically.

Relevant resources include:

- File streams.
- Network streams.
- Database connections.
- Native handles.
- Cancellation token sources.
- Timers.
- Browser controls.
- Operating system resources.

### 14.2. IDisposable

The IDisposable interface provides
a mechanism for deterministic
resource cleanup.

An illustrative example is:

```csharp
using var stream = File.OpenRead(path);
```

The resource is disposed when
execution leaves the applicable
scope.

### 14.3. IAsyncDisposable

Some resources support asynchronous
disposal through IAsyncDisposable.

An illustrative example is:

```csharp
await using var stream =
    File.OpenRead(path);
```

Asynchronous disposal should be
used where appropriate for the
resource and execution context.

### 14.4. Resource Ownership

Application components should
clearly establish resource ownership.

Relevant considerations include:

- Which component creates the resource.
- Which component controls its lifetime.
- Whether the resource is shared.
- Which component disposes the resource.
- Whether disposal is synchronous or asynchronous.

### 14.5. Event Subscription Management

Event subscriptions may retain
references to application objects.

Long-lived event publishers should
not unnecessarily retain objects
that are no longer required.

Applicable subscriptions should
be removed when their associated
components are disposed or
deactivated.

---

## 15. Asynchronous Programming

### 15.1. Overview

Twain performs operations that may
require significant execution time
or external communication.

Examples include:

- MediaWiki API requests.
- Article loading.
- Article saving.
- List generation.
- Redirect resolution.
- Wiki configuration retrieval.
- Custom module compilation.
- Application update downloading.
- File operations.
- Diagnostic operations.

Asynchronous programming helps
prevent these operations from
unnecessarily blocking application
interaction.

### 15.2. Task-based Programming

Modern .NET provides Task-based
asynchronous programming.

An illustrative example is:

```csharp
public async Task<string> LoadTextAsync(
    CancellationToken cancellationToken)
{
    return await File.ReadAllTextAsync(
        "article.txt",
        cancellationToken);
}
```

### 15.3. Asynchronous Naming

Methods that expose asynchronous
operations should generally use
the Async suffix.

Examples include:

- LoadArticleAsync.
- SaveArticleAsync.
- MakeListAsync.
- ResolveRedirectsAsync.
- CompileModuleAsync.
- CheckForUpdatesAsync.

Names should reflect actual method
behavior.

### 15.4. Task Return Types

| Return Type | General Purpose |
|-------------|-----------------|
| Task | Asynchronous operation without a result. |
| Task<T> | Asynchronous operation returning a result. |
| ValueTask | Specialized asynchronous operation without a result. |
| ValueTask<T> | Specialized asynchronous operation returning a result. |

ValueTask should generally be
introduced only when its additional
complexity provides a demonstrated
benefit.

### 15.5. Async Void

Async void methods should generally
be limited to applicable event
handlers.

Ordinary asynchronous operations
should return an appropriate
Task-based result.

This supports:

- Exception observation.
- Completion tracking.
- Cancellation coordination.
- Automated testing.
- Operation composition.

### 15.6. Blocking Asynchronous Operations

Blocking on asynchronous operations
may introduce:

- User interface freezes.
- Deadlocks.
- Thread starvation.
- Delayed cancellation.
- Reduced application responsiveness.

Examples requiring careful review
include:

- Task.Wait().
- Task.Result.
- GetAwaiter().GetResult().

Existing synchronous compatibility
boundaries should be modernized
incrementally where appropriate.

### 15.7. Asynchronous Exception Handling

Exceptions from asynchronous
operations should be observed and
handled at appropriate application
boundaries.

Unobserved tasks and silent
background failures should be
avoided.

---

## 16. Threading and Cancellation

### 16.1. Historical Threading

Historical AutoWikiBrowser
implementations used threading
mechanisms associated with
.NET Framework development.

Some historical mechanisms are
unsupported or inappropriate
within modern .NET.

### 16.2. Thread.Abort Removal

Twain's modernization removed
reliance on Thread.Abort for
applicable processing operations.

Forced thread termination is
not supported as a general
operation cancellation mechanism
in modern .NET.

### 16.3. Cooperative Cancellation

Modern .NET supports cooperative
cancellation through:

- CancellationToken.
- CancellationTokenSource.
- OperationCanceledException.
- Cancellation-aware asynchronous APIs.

An illustrative example is:

```csharp
public async Task ProcessAsync(
    CancellationToken cancellationToken)
{
    cancellationToken.ThrowIfCancellationRequested();

    await Task.Delay(
        100,
        cancellationToken);
}
```

### 16.4. Twain Cancellation Responsibilities

Cancellation is particularly relevant
to:

- Article processing.
- List generation.
- Background requests.
- Network operations.
- Long-running analysis.
- Application shutdown.

Cancellation should preserve
appropriate application state.

### 16.5. Cancellation Propagation

Cancellation tokens should be
propagated through applicable
operation boundaries.

A cancellation request should not
be ignored solely because an
operation invokes another service
or processing component.

### 16.6. Cancellation and Errors

Expected operation cancellation
should remain distinguishable
from unexpected application
failures.

Cancellation should not automatically
be presented as an application error.

### 16.7. User Interface Thread

Avalonia user interface operations
must follow applicable UI thread
requirements.

Background operations should not
directly modify UI controls from
inappropriate execution contexts.

Additional information is available in:

[Avalonia.md](Avalonia.md)

### 16.8. Shared State

Concurrent access to shared
application state requires
appropriate coordination.

Potential mechanisms include:

- Immutable state.
- Thread-safe collections.
- Synchronization primitives.
- Controlled operation ownership.
- Asynchronous synchronization.
- Message-based coordination.

Synchronization should remain
proportionate to the application's
actual concurrency requirements.

---

## 17. Networking

### 17.1. Overview

Twain communicates with MediaWiki
installations and other applicable
services through network APIs.

Networking responsibilities include:

- Authentication.
- Article retrieval.
- Article editing.
- Wiki configuration retrieval.
- List generation.
- Redirect resolution.
- CAPTCHA handling.
- Application update discovery.
- Application update downloading.

### 17.2. HttpClient

Modern .NET provides HttpClient
for HTTP communication.

Twain's networking modernization
includes migration toward modern
HTTP communication infrastructure.

### 17.3. HttpClient Lifetime

HTTP client and handler lifetime
should be managed appropriately.

Unnecessary creation and disposal
of HTTP clients for every request
may introduce resource management
and connection reuse problems.

Client configuration should
account for:

- Connection reuse.
- DNS changes.
- Authentication.
- Cookie handling.
- Request headers.
- Proxy configuration.
- Timeouts.
- Cancellation.

### 17.4. Session Isolation

HTTP communication associated
with authenticated wiki sessions
requires appropriate isolation.

Authentication cookies, tokens,
and site-specific permissions
must not unintentionally propagate
between unrelated profiles or
wiki sessions.

### 17.5. Request Cancellation

Network operations should support
cancellation where practical.

Cancellation should remain
distinguishable from:

- Request timeout.
- Network failure.
- Authentication failure.
- API rejection.
- Application shutdown.

### 17.6. Retry Behavior

Retry behavior should account for
the nature of the operation.

Potential retry candidates include:

- Temporary network failures.
- Temporary service interruptions.
- Applicable read-only requests.
- Explicitly retryable API responses.

Editing operations require additional
care because an unsuccessful client
response does not necessarily mean
the server failed to process the edit.

### 17.7. Network Security

Networking infrastructure should
use appropriate security practices.

These include:

- HTTPS where supported.
- Normal certificate validation.
- Protected authentication information.
- Appropriate request identification.
- Appropriate timeout handling.
- Sensitive information redaction.
- Avoidance of unnecessary credential logging.

### 17.8. Legacy Networking

Remaining legacy networking
implementations should be evaluated
incrementally.

Modernization should preserve
existing MediaWiki compatibility
and application behavior.

Additional information is available in:

[MediaWikiAPI.md](MediaWikiAPI.md)

---

## 18. Text Processing

### 18.1. Overview

Text processing represents a
principal responsibility of Twain.

Relevant operations include:

- Wikitext parsing.
- General Fixes.
- Find and Replace.
- Reference processing.
- Article Alerts.
- Tagger processing.
- Wikilink analysis.
- Redirect-related processing.
- Edit summary generation.

### 18.2. String Immutability

.NET strings are immutable.

Operations that modify string
content generally produce new
string values.

Repeated text modifications may
therefore introduce additional
allocations.

### 18.3. StringBuilder

StringBuilder may be appropriate
for constructing or modifying
text through repeated append
operations.

Potential applications include:

- Diagnostic formatting.
- Edit summary construction.
- Generated source code.
- Generated reports.
- Structured text reconstruction.

StringBuilder should not automatically
replace every ordinary string
operation.

### 18.4. Span-based Processing

Modern .NET provides Span<T>
and ReadOnlySpan<T> for applicable
allocation-conscious processing.

Potential applications include:

- Text scanning.
- Character inspection.
- Token recognition.
- Parsing.
- Temporary buffer processing.

Span-based modernization should
be introduced where it provides
meaningful benefits without
unnecessary complexity.

### 18.5. Regular Expressions

Regular expressions remain useful
for appropriate text recognition
and replacement operations.

However, complex structured
wikitext may require dedicated
parsing infrastructure.

Potential regular expression
considerations include:

- Execution time.
- Backtracking behavior.
- Timeout configuration.
- Repeated compilation.
- Pattern reuse.
- Unicode behavior.
- Culture-sensitive behavior.
- Protected text regions.

### 18.6. Generated Regular Expressions

Modern .NET supports source-generated
regular expressions for suitable
compile-time patterns.

An illustrative example is:

```csharp
[GeneratedRegex(@"\s+")]
private static partial Regex WhitespaceRegex();
```

Generated regular expressions
may be appropriate for stable
application-defined patterns.

They are not a direct replacement
for dynamically supplied user
patterns.

### 18.7. Structured Parsing

Twain's modernization increasingly
uses structured parsing for complex
wikitext constructs.

Relevant examples include:

- Reference opening tags.
- Reference occurrences.
- Reference relationships.
- Protected text regions.
- Wikilink occurrences.
- Redirect information.

Structured parsing should preserve
original text and source positions
where practical.

### 18.8. Non-destructive Analysis

Parsers, scanners, and analyzers
should not implicitly modify
article content.

Analysis and modification should
remain distinguishable application
responsibilities.

This supports:

- Reliable diagnostics.
- Accurate source locations.
- Improved regression testing.
- Improved edit summaries.
- Reduced unintended modifications.
- Improved user confidence.

---

## 19. Unicode and Globalization

### 19.1. Overview

Twain supports MediaWiki content
that may contain numerous languages,
writing systems, and formatting
conventions.

Text processing must account for
Unicode and globalization
requirements.

### 19.2. Unicode Considerations

Relevant considerations include:

- Combining characters.
- Supplementary Unicode characters.
- Surrogate pairs.
- Grapheme clusters.
- Non-breaking spaces.
- Directional control characters.
- Right-to-left writing systems.
- Unicode normalization.
- Language-specific punctuation.

### 19.3. Character Representation

A .NET char represents a UTF-16
code unit.

A char does not necessarily
represent an entire Unicode
character or user-perceived
character.

Where required, processing may
use:

- System.Text.Rune.
- StringInfo.
- Unicode-aware regular expressions.
- Appropriate globalization APIs.

### 19.4. Text Encoding

Relevant text encodings may
include:

- UTF-8.
- UTF-16.
- Historical code-page encodings.

UTF-8 should generally be
preferred for modern interoperable
text files and network data
where appropriate.

### 19.5. Legacy Encoding Compatibility

Some historical files or
configuration formats may require
legacy code-page support.

Modern .NET can provide applicable
code-page encodings through
registered encoding providers.

An illustrative registration is:

```csharp
Encoding.RegisterProvider(
    CodePagesEncodingProvider.Instance);
```

Legacy encoding support should
be retained where required for
verified compatibility.

### 19.6. Culture-sensitive Operations

Culture-sensitive operations may
affect:

- String comparison.
- Case conversion.
- Sorting.
- Date formatting.
- Number formatting.
- Text recognition.

Application behavior should
distinguish between:

- User-interface culture.
- Wiki language.
- Article language.
- Site-specific configuration.
- Culture-independent identifiers.

### 19.7. String Comparisons

String comparisons should use
explicit comparison behavior
where practical.

Examples include:

- StringComparison.Ordinal.
- StringComparison.OrdinalIgnoreCase.
- StringComparison.CurrentCulture.
- StringComparison.InvariantCulture.

The appropriate comparison depends
on the meaning of the compared
values.

### 19.8. Wiki-specific Formatting

General Fixes and other text
processing rules should account
for applicable wiki and language
requirements.

Formatting rules appropriate to
English Wikipedia may not be
appropriate to every MediaWiki
installation.

Language applicability should
be evaluated per processing rule
rather than through unnecessary
blanket language exclusions.

---

## 20. Serialization and Configuration

### 20.1. Overview

.NET provides serialization
capabilities for application
configuration, structured data,
and external communication.

Relevant Twain data formats
include:

- JSON.
- XML.
- JSON Lines.
- Plain text.
- MediaWiki API responses.

### 20.2. JSON

JSON may be used for:

- Application configuration.
- Profile metadata.
- Appearance settings.
- MediaWiki API responses.
- Diagnostic records.
- Structured application data.

Modern .NET provides JSON
serialization infrastructure
through System.Text.Json.

The actual serializer used by
each Twain component should
be determined from its
implementation.

### 20.3. XML

XML remains relevant to:

- Historical application settings.
- Compatibility configuration.
- Existing user files.
- Applicable structured data.
- Legacy application behavior.

XML support should not be removed
without evaluating existing user
compatibility requirements.

### 20.4. Configuration Versioning

Persisted configuration formats
should account for future
schema changes.

Potential mechanisms include:

- Schema version identifiers.
- Default values.
- Backward-compatible readers.
- Explicit migration procedures.
- Validation.
- Backup and recovery.

### 20.5. Atomic File Operations

Important configuration files
should be protected against
partial or interrupted writes.

Potential approaches include:

- Temporary file generation.
- Validation before replacement.
- Atomic replacement where supported.
- Backup creation.
- Recovery procedures.

### 20.6. Configuration Separation

Configuration storage should
distinguish between:

- User preferences.
- Application state.
- Profile metadata.
- Authentication credentials.
- Temporary session information.
- Diagnostic information.

Sensitive credentials should not
be stored as ordinary unprotected
configuration values.

### 20.7. Legacy Configuration

Registry and legacy profile
migration remain separate Twain
development workstreams.

Modern configuration infrastructure
should preserve required compatibility
while reducing unnecessary
platform-specific dependencies.

---

## 21. Dependency Management

### 21.1. Overview

Twain uses NuGet to manage
applicable .NET package
dependencies.

Dependency management supports:

- Package restoration.
- Version control.
- Compatibility management.
- Dependency updates.
- Security maintenance.
- Build reproducibility.

### 21.2. Principal Dependency Areas

| Dependency Area | Responsibility |
|-----------------|----------------|
| Avalonia | Desktop presentation. |
| Roslyn | Dynamic compilation. |
| NUnit | Automated testing. |
| Velopack | Installation and updating. |
| Nerdbank.GitVersioning | Application version generation. |
| WebView2 | Embedded Windows browser functionality. |
| .NET Runtime Libraries | Fundamental application services. |

Additional dependencies are
identified through the actual
project configurations.

### 21.3. Direct Dependencies

Direct dependencies are packages
explicitly referenced by a project.

Direct references should have
a clear application or development
purpose.

### 21.4. Transitive Dependencies

Transitive dependencies are
introduced through other
dependencies.

Transitive dependencies should
be considered during:

- Security reviews.
- Dependency upgrades.
- Compatibility investigation.
- Published application size analysis.
- Licensing reviews.

### 21.5. Dependency Inventory

An illustrative dependency
inventory command is:

```powershell
dotnet list package --include-transitive
```

The command should be executed
against the appropriate solution
or project.

### 21.6. Outdated Dependencies

An illustrative dependency
review command is:

```powershell
dotnet list package --outdated
```

An available package update
does not independently establish
that the update should be adopted.

### 21.7. Vulnerable Dependencies

An illustrative vulnerability
review command is:

```powershell
dotnet list package --vulnerable --include-transitive
```

Reported vulnerabilities should
be evaluated according to:

- Affected package version.
- Actual application usage.
- Exploitability.
- Available corrections.
- Compatibility requirements.
- Application distribution exposure.

### 21.8. Dependency Removal

Dependencies should be removed
when they are no longer required
and their removal has been
appropriately validated.

Dependency removal should consider:

- Direct usage.
- Indirect usage.
- Reflection.
- Dynamic compilation.
- Native dependencies.
- Resource loading.
- Application publishing.
- Legacy compatibility.

---

## 22. Legacy Technology Modernization

### 22.1. Overview

Twain retains historical
compatibility requirements
associated with its AutoWikiBrowser
origins.

Legacy technology modernization
should remain incremental and
supported by regression testing.

### 22.2. Windows Forms

Avalonia has replaced Windows
Forms as Twain's principal
presentation technology.

Remaining Windows Forms dependencies
should be evaluated for:

- Actual usage.
- Compatibility requirements.
- Replacement availability.
- Platform restrictions.
- Distribution size impact.

### 22.3. CodeDOM

Roslyn has replaced CodeDOM as
Twain's principal custom module
compilation technology.

Remaining historical CodeDOM
references should be evaluated
according to their actual
compatibility requirements.

### 22.4. System.Web

Modern .NET does not provide
the traditional System.Web
application framework.

Historical dependencies should
use appropriate modern alternatives
where required.

### 22.5. Windows Registry

Historical registry configuration
remains relevant to existing
user migration requirements.

New configuration infrastructure
should avoid unnecessary registry
dependencies where practical.

### 22.6. Legacy Threading

Unsupported or inappropriate
legacy threading mechanisms
should be replaced with modern
cancellation-aware processing
infrastructure.

### 22.7. Legacy Plugin Infrastructure

Historical plugin infrastructure
may depend on:

- Windows Forms.
- .NET Framework.
- Historical assembly identities.
- Legacy application interfaces.
- Historical plugin loading mechanisms.

Plugin architecture modernization
remains a separate development
workstream.

### 22.8. Compatibility Identifiers

Historical AutoWikiBrowser
identifiers may remain necessary
for:

- Configuration migration.
- Custom module compatibility.
- Plugin compatibility.
- Historical attribution.
- Existing user data.

Remaining compatibility identifiers
should be evaluated individually.

### 22.9. Modernization Safety

Legacy code should not be removed
solely because it appears obsolete.

Removal should be supported by:

- Usage investigation.
- Compatibility analysis.
- Appropriate replacement functionality.
- Automated regression testing.
- Manual validation where required.

---

## 23. Assembly Loading

### 23.1. Overview

.NET assemblies contain managed
application code and associated
metadata.

Twain uses assemblies for:

- Application projects.
- Third-party dependencies.
- Runtime libraries.
- Custom module compilation.
- Expression evaluation.
- Potential extension infrastructure.

### 23.2. Assembly References

Assembly references should be
managed through appropriate
project and dependency
configuration.

Dynamic compilation may require
additional reference resolution
at runtime.

### 23.3. AssemblyLoadContext

Modern .NET provides
AssemblyLoadContext for controlling
applicable assembly loading
behavior.

Potential uses include:

- Dependency resolution.
- Dynamic assembly loading.
- Plugin isolation.
- Collectible assembly contexts.
- Custom module lifetime management.

### 23.4. Collectible Assembly Contexts

Collectible assembly contexts
may support unloading eligible
dynamically loaded assemblies.

Successful unloading requires
that relevant references to the
loaded assemblies and associated
objects are no longer retained.

Collectible contexts should be
evaluated carefully before adoption.

### 23.5. Security Boundaries

Assembly loading isolation is
not equivalent to a security
sandbox.

Dynamically loaded managed code
may execute with the application's
available operating system
permissions.

### 23.6. Dynamic Compilation

Twain's Roslyn infrastructure
generates assemblies for applicable
custom modules and expression
evaluation.

Additional information is available in:

[Roslyn.md](Roslyn.md)

---

## 24. Error Handling

### 24.1. Overview

.NET provides structured exception
handling for application failures.

Twain should distinguish between:

- Expected operation results.
- Validation failures.
- User cancellation.
- External service failures.
- Recoverable application errors.
- Unexpected application defects.
- Critical application failures.

### 24.2. Exception Handling

Exceptions should be handled
at boundaries capable of
responding appropriately.

Exceptions should not be
silently ignored without an
appropriate technical reason.

### 24.3. Argument Validation

Public and shared application
components should validate
arguments where appropriate.

An illustrative example is:

```csharp
ArgumentNullException.ThrowIfNull(text);
```

Validation should communicate
the actual violated requirement.

### 24.4. Exception Preservation

When rethrowing an existing
exception, its original stack
information should generally
be preserved.

An illustrative example is:

```csharp
catch (Exception)
{
    throw;
}
```

Exception wrapping should preserve
the underlying exception where
additional context is necessary.

### 24.5. Expected Failures

Expected application conditions
may be better represented through:

- Structured result models.
- Validation results.
- Explicit status values.
- Domain-specific exceptions.
- Cancellation results.

The appropriate approach depends
on the responsibility of the
affected component.

### 24.6. User-facing Errors

User-facing error information
should provide useful context
without unnecessarily exposing
internal implementation details
or sensitive information.

Detailed technical information
may be retained through applicable
diagnostic infrastructure.

### 24.7. Diagnostic Integration

Error handling should integrate
with Twain's diagnostic
infrastructure where appropriate.

Relevant information may include:

- Operation identity.
- Exception type.
- Error message.
- Stack trace.
- Application version.
- Execution context.
- Relevant non-sensitive state.

---

## 25. Diagnostics and Observability

### 25.1. Overview

Modern .NET provides infrastructure
for application diagnostics and
performance investigation.

Relevant diagnostic capabilities
include:

- Exception information.
- Stack traces.
- Runtime counters.
- Event tracing.
- Memory dumps.
- Application logging.
- Activity tracing.
- Performance profiling.

### 25.2. Twain Diagnostic Infrastructure

Twain includes a dedicated
diagnostics project.

Diagnostic responsibilities may
include:

- Local diagnostic records.
- Error investigation.
- Operation tracing.
- Application troubleshooting.
- Future processing diagnostics.

The actual diagnostic configuration
and available diagnostic events
are determined by the implementation.

### 25.3. Structured Diagnostics

Structured diagnostic information
may include:

- Timestamp.
- Operation name.
- Event category.
- Severity.
- Duration.
- Result.
- Error information.
- Application version.
- Correlation identifier.

Structured information may
support improved filtering,
analysis, and troubleshooting.

### 25.4. Sensitive Information

Diagnostic records should avoid
unnecessary inclusion of:

- Passwords.
- Authentication cookies.
- Access tokens.
- CSRF tokens.
- Private configuration.
- Sensitive user information.
- Unnecessary article content.

### 25.5. Diagnostic Tools

| Tool | General Purpose |
|------|-----------------|
| Visual Studio Diagnostic Tools | Interactive development diagnostics. |
| dotnet-counters | Runtime counter monitoring. |
| dotnet-trace | Runtime event trace collection. |
| dotnet-dump | Managed process dump collection and analysis. |
| dotnet-gcdump | Managed heap investigation. |
| EventPipe | Runtime diagnostic event infrastructure. |
| PerfView | Applicable performance and memory investigation. |

Tool availability and platform
support should be evaluated
according to the diagnostic
environment.

### 25.6. Diagnostic Collection

Diagnostic collection should
remain proportionate to the
investigation.

Diagnostic tools may introduce
additional overhead or collect
sensitive process information.

Diagnostic files should be
handled appropriately.

---

## 26. Application Performance

### 26.1. Overview

Application performance represents
an important continuing Twain
development responsibility.

Modern .NET provides numerous
performance capabilities, but
application performance also
depends on architecture and
implementation.

### 26.2. Performance Areas

Potential Twain performance
investigation areas include:

- Application startup.
- User interface responsiveness.
- Article retrieval.
- Article processing.
- Reference analysis.
- General Fixes.
- Regular expression execution.
- Wikilink analysis.
- List generation.
- Redirect resolution.
- Custom module compilation.
- Editor synchronization.
- Difference generation.
- Article preview.
- Configuration loading.
- Memory consumption.

### 26.3. Performance Measurements

| Measurement | Purpose |
|-------------|---------|
| Startup Duration | Measures application initialization time. |
| Article Load Duration | Measures article retrieval and initialization. |
| Processing Duration | Measures applicable article processing. |
| API Request Duration | Measures external request latency. |
| Allocation Volume | Measures managed memory allocation. |
| Managed Heap Size | Measures retained managed memory. |
| Working Set | Measures process-resident memory. |
| CPU Utilization | Measures processor usage. |
| UI Response Duration | Measures interaction responsiveness. |
| Compilation Duration | Measures custom module compilation time. |
| List Generation Duration | Measures list provider performance. |

### 26.4. Measurement Before Optimization

Performance improvements should
generally follow a measurement-based
approach:

1. Identify the affected operation.
2. Establish a reproducible workload.
3. Measure the existing behavior.
4. Identify the principal bottleneck.
5. Evaluate an appropriate correction.
6. Implement the correction.
7. Repeat the measurements.
8. Validate functional correctness.
9. Record meaningful results.

### 26.5. CPU-bound Operations

CPU-bound operations may include:

- Wikitext parsing.
- Regular expression processing.
- Reference analysis.
- Difference generation.
- Custom module compilation.
- Large collection processing.

Potential improvements should
be evaluated according to
measured execution behavior.

### 26.6. I/O-bound Operations

I/O-bound operations may include:

- MediaWiki API requests.
- File operations.
- Configuration loading.
- Application update downloading.
- External service communication.

Asynchronous processing may
improve responsiveness without
necessarily reducing the external
operation's duration.

### 26.7. Caching

Caching may improve performance
when expensive information is
reused.

Caching should account for:

- Data lifetime.
- Cache invalidation.
- Memory consumption.
- Wiki identity.
- User identity.
- Session identity.
- Data freshness.
- Thread safety.

### 26.8. Parallel Processing

Parallel processing should not
be introduced indiscriminately.

Relevant considerations include:

- MediaWiki API restrictions.
- Operation ordering.
- User interaction.
- Shared application state.
- Resource consumption.
- Cancellation.
- Error handling.
- Deterministic processing.

### 26.9. Performance Workstream

Detailed application performance
investigation remains a separate
Twain development workstream.

This document establishes
general technical guidance
rather than prescribing
unmeasured optimizations.

---

## 27. Cross-platform Development

### 27.1. Overview

Modern .NET supports application
development across multiple
operating systems.

Avalonia provides Twain with
a cross-platform presentation
foundation.

However, the use of modern
.NET and Avalonia does not
independently establish complete
cross-platform compatibility.

### 27.2. Current Platform Status

| Platform | Status |
|----------|--------|
| Windows x64 | Current principal distribution target. |
| Windows ARM64 | Potential future distribution target. |
| Linux x64 | Potential future distribution target. |
| Linux ARM64 | Potential future distribution target. |
| macOS Intel | Potential future distribution target. |
| macOS Apple Silicon | Potential future distribution target. |

### 27.3. Platform-specific Dependencies

Potential platform-specific
dependencies include:

- Windows Credential Manager.
- Windows Registry.
- WebView2.
- Native browser hosting.
- Native notification mechanisms.
- Native file dialogs.
- Installation infrastructure.
- Application update infrastructure.
- Legacy plugin dependencies.

### 27.4. Platform Abstractions

Platform-specific functionality
may be isolated through
appropriate interfaces and
implementations.

Potential abstraction areas
include:

- Credential storage.
- Application paths.
- Notification services.
- Browser hosting.
- Clipboard services.
- File selection.
- Operating system integration.

Abstractions should be introduced
according to actual architectural
requirements.

### 27.5. File System Compatibility

Cross-platform file handling
should account for:

- Path separators.
- Case sensitivity.
- Invalid filename characters.
- File permissions.
- Application data directories.
- Temporary directories.
- Symbolic links.
- File locking.
- Executable permissions.

.NET path and environment APIs
should be preferred over
hard-coded operating system
assumptions.

### 27.6. Platform Detection

Where platform-specific behavior
is required, modern .NET provides
operating system detection APIs.

An illustrative example is:

```csharp
if (OperatingSystem.IsWindows())
{
    // Windows-specific operation.
}
```

Platform checks should not
become a substitute for appropriate
architectural separation.

### 27.7. Cross-platform Validation

Each supported platform requires
appropriate validation of:

- Application compilation.
- Automated tests.
- Application startup.
- User interface behavior.
- Editor integration.
- Authentication.
- Credential storage.
- File operations.
- Article processing.
- Installation.
- Application updating.

### 27.8. Migration Scope

Cross-platform target framework
migration remains a separate
development workstream.

Platform support should be
introduced incrementally without
unnecessarily disrupting the
existing Windows application.

---

## 28. Build Infrastructure

### 28.1. Overview

.NET provides development and
build infrastructure through
the SDK, MSBuild, and the
.NET command-line interface.

### 28.2. Environment Information

An illustrative environment
inspection command is:

```powershell
dotnet --info
```

Installed SDKs may be inspected
using:

```powershell
dotnet --list-sdks
```

Installed runtimes may be
inspected using:

```powershell
dotnet --list-runtimes
```

### 28.3. Dependency Restoration

An illustrative restoration
command is:

```powershell
dotnet restore
```

### 28.4. Solution Compilation

An illustrative compilation
command is:

```powershell
dotnet build
```

Release configuration compilation
may be performed using:

```powershell
dotnet build --configuration Release
```

### 28.5. Automated Testing

An illustrative test execution
command is:

```powershell
dotnet test
```

### 28.6. Build Cleanup

An illustrative build cleanup
command is:

```powershell
dotnet clean
```

Build cleanup should not be
used as a substitute for
investigating persistent
configuration or compilation
problems.

### 28.7. Build Reproducibility

Build reproducibility may depend on:

- Source revision.
- SDK version.
- Dependency versions.
- Project configuration.
- Build configuration.
- Runtime identifier.
- Environment configuration.
- Generated version information.

### 28.8. Continuous Integration

GitHub Actions provides Twain's
automated development and release
infrastructure.

Additional information is available in:

[GitHubActions.md](GitHubActions.md)

---

## 29. Automated Testing

### 29.1. Overview

Twain uses NUnit for automated
regression testing.

Modern .NET provides infrastructure
for test compilation, discovery,
execution, and reporting.

### 29.2. Test Responsibilities

Relevant automated testing areas
include:

- Wikitext parsing.
- Reference processing.
- General Fixes.
- Article Alerts.
- Wikilink analysis.
- Redirect resolution.
- List providers.
- Find and Replace.
- Custom modules.
- CAPTCHA handling.
- Configuration serialization.
- Profile management.
- MediaWiki API behavior.
- Editing session behavior.
- Cancellation.

### 29.3. Platform-independent Testing

Core functionality should be
independently testable without
unnecessary desktop presentation
dependencies.

This supports:

- Faster regression investigation.
- Improved test reliability.
- Improved architectural separation.
- Future cross-platform validation.

### 29.4. Asynchronous Testing

Asynchronous tests should observe
the completion and results of
the operations being tested.

Tests should not unintentionally
complete before their associated
asynchronous operations finish.

### 29.5. Regression Testing

Functional corrections should
include regression tests where
practical.

Regression tests should establish
the intended behavior rather
than merely duplicate the
implementation.

### 29.6. Testing Documentation

Additional information is available in:

[NUnit.md](NUnit.md)

---

## 30. Application Publishing

### 30.1. Overview

Application publishing generates
the files required for application
distribution.

Publishing is distinct from
ordinary solution compilation.

### 30.2. Framework-dependent Deployment

Framework-dependent deployment
requires an appropriate .NET
runtime to be available on
the target system.

Potential advantages include:

- Reduced application distribution size.
- Shared runtime servicing.
- Reduced runtime duplication.

Potential disadvantages include:

- External runtime prerequisites.
- Runtime availability requirements.
- Additional installation complexity.
- Potential runtime compatibility differences.

### 30.3. Self-contained Deployment

Self-contained deployment includes
the applicable .NET runtime
with the distributed application.

Potential advantages include:

- Reduced external .NET prerequisites.
- Controlled runtime availability.
- Simplified application installation.
- Improved distribution consistency.

Potential disadvantages include:

- Increased distribution size.
- Runtime duplication.
- Platform-specific distribution.
- Application republishing for applicable
  runtime security updates.

Self-contained deployment does
not eliminate every possible
operating system or native
dependency requirement.

### 30.4. Single-file Publishing

Single-file publishing bundles
eligible application components
into a principal executable.

Potential advantages include:

- Simplified distribution.
- Reduced visible file count.
- Improved application organization.

Potential considerations include:

- Native library handling.
- Resource extraction.
- Dynamic assembly loading.
- Assembly location assumptions.
- External content files.
- Diagnostic behavior.

Single-file publishing does not
necessarily produce a distribution
containing only one physical file.

### 30.5. Current Distribution Objectives

Twain's current distribution
objectives include:

- Windows x64 deployment.
- Self-contained runtime distribution.
- Appropriate single-file publishing.
- Required application resources.
- Required native dependencies.
- Velopack-compatible packaging.

The authoritative publishing
configuration is maintained in
the applicable project and
workflow files.

### 30.6. Illustrative Publishing Command

```powershell
dotnet publish Twain.Desktop/Twain.Desktop.csproj `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    --output ./publish
```

This command illustrates relevant
.NET publishing capabilities.

It does not replace Twain's
verified production publishing
configuration.

### 30.7. Published Application Validation

Published application validation
should include:

- Application startup.
- Avalonia initialization.
- Monaco Editor initialization.
- WebView2 integration.
- MediaWiki communication.
- Article processing.
- Custom module compilation.
- Configuration loading.
- Profile functionality.
- Diagnostic functionality.
- Application updating.

Successful development builds
do not independently establish
successful published application
behavior.

---

## 31. Distribution Size Optimization

### 31.1. Overview

Modern .NET provides several
capabilities that may affect
published application size.

Distribution size optimization
should preserve application
functionality and reliability.

### 31.2. Distribution Size Contributors

Potential contributors include:

- Self-contained .NET runtime.
- Managed application assemblies.
- Third-party assemblies.
- Native libraries.
- Browser integration components.
- Avalonia resources.
- Monaco Editor resources.
- Compiler infrastructure.
- Debugging information.
- Legacy framework dependencies.
- Duplicate resources.

### 31.3. Dependency Removal

Removing unused dependencies
may reduce application size
and architectural complexity.

Dependency removal should be
supported by usage investigation
and published application
validation.

### 31.4. Assembly Trimming

.NET supports assembly trimming
for compatible applications.

Trimming removes eligible code
that is determined to be
unnecessary.

Potential compatibility concerns
include:

- Reflection.
- Dynamic assembly loading.
- Roslyn compilation.
- Serialization.
- Plugin infrastructure.
- Resource discovery.
- Framework-specific initialization.

Trimming should not be enabled
indiscriminately.

### 31.5. ReadyToRun

ReadyToRun compilation may
reduce some runtime compilation
requirements.

Potential trade-offs include:

- Increased published application size.
- Additional publishing requirements.
- Platform-specific output.
- Variable startup performance benefits.

ReadyToRun should be evaluated
using measured application behavior.

### 31.6. Native AOT

Native Ahead-of-Time compilation
provides an alternative deployment
model for compatible applications.

Twain's dynamic compilation and
assembly loading requirements
present significant compatibility
considerations.

Native AOT should not be assumed
to be a practical replacement
for Twain's current managed
deployment architecture.

### 31.7. Compression

Application packaging and
publishing compression may
affect:

- Download size.
- Installation duration.
- Application startup.
- Temporary extraction.
- CPU consumption.
- Update package size.

Compression should be evaluated
against the actual distribution
and execution requirements.

### 31.8. Size Measurements

| Measurement | Purpose |
|-------------|---------|
| Published Directory Size | Measures uncompressed publishing output. |
| Published File Count | Measures physical distribution complexity. |
| Principal Executable Size | Measures executable bundle size. |
| Installer Size | Measures initial installation download size. |
| Full Package Size | Measures complete update package size. |
| Delta Package Size | Measures applicable incremental update size. |
| Installed Application Size | Measures installed storage requirements. |

### 31.9. Historical Baseline

Twain's initial modernization
distribution was approximately
301 MiB uncompressed.

This historical measurement
provides a useful reference
for future distribution
optimization.

It should not be interpreted
as the current published
application size without
additional measurement.

### 31.10. Optimization Workstream

Published application size
optimization remains a separate
Twain development workstream.

Optimization should prioritize:

- Verified dependency removal.
- Removal of unnecessary legacy components.
- Appropriate resource organization.
- Measured publishing configuration improvements.
- Preservation of application functionality.

---

## 32. Application Distribution and Updating

### 32.1. Overview

Twain uses Velopack for applicable
application installation and
update distribution.

The .NET publishing process
provides the application files
used by the packaging
infrastructure.

### 32.2. Distribution Responsibilities

| Technology | Responsibility |
|------------|----------------|
| .NET SDK | Application compilation and publishing. |
| Nerdbank.GitVersioning | Application version generation. |
| Velopack | Installation and update packaging. |
| GitHub Actions | Automated build and release operations. |
| GitHub Releases | Published distribution assets. |

### 32.3. Runtime Servicing

Self-contained application
distribution includes the
applicable runtime components.

Runtime security servicing may
therefore require:

- Updating the development SDK
  or runtime configuration.
- Republishing the application.
- Generating updated packages.
- Publishing a corrective release.
- Distributing the updated application.

### 32.4. Update Compatibility

Framework and dependency upgrades
should preserve compatibility
with Twain's installation and
update infrastructure.

Validation should include
updating an existing supported
application installation.

### 32.5. Distribution Documentation

Additional information is available in:

- [Velopack.md](Velopack.md)
- [Nerdbank.GitVersioning.md](Nerdbank.GitVersioning.md)
- [GitHubActions.md](GitHubActions.md)

---

## 33. Application Security

### 33.1. Overview

.NET provides infrastructure
that supports application
security.

Application security also depends
on appropriate implementation,
configuration, and dependency
management.

### 33.2. Security Maintenance

Relevant security maintenance
areas include:

- Supported runtime versions.
- Runtime security servicing.
- NuGet dependency security.
- Authentication infrastructure.
- Network communication.
- Credential storage.
- Configuration protection.
- Diagnostic redaction.
- Application distribution integrity.

### 33.3. Credential Protection

Authentication credentials
should be stored using
appropriate protected storage
mechanisms.

Credentials should not be
unnecessarily exposed through:

- Application configuration.
- Source code.
- Diagnostic logs.
- Exception messages.
- Temporary files.
- Exported user settings.

### 33.4. Untrusted Input

Twain processes information
from users and external
MediaWiki installations.

Potentially untrusted input
includes:

- Wikitext.
- API responses.
- User-defined regular expressions.
- Configuration files.
- Article lists.
- Custom module source.
- External URLs.
- Embedded web content.

Input should be handled
according to its intended
purpose and trust level.

### 33.5. Custom Module Security

Custom modules execute
user-provided code.

Roslyn compilation does not
provide a security sandbox.

Users should execute custom
modules only when they trust
the source and behavior of
the module.

### 33.6. Regular Expression Security

User-defined regular expressions
may introduce excessive execution
time or resource consumption.

Applicable regular expression
operations should consider
timeout and cancellation
requirements.

### 33.7. Serialization Security

Configuration and external
data deserialization should
avoid unnecessary execution
of untrusted code.

Historical unsafe serialization
mechanisms should not be
introduced into modern
application components.

### 33.8. Security Updates

Security-related framework and
dependency updates should be
evaluated according to their
severity and applicability.

Critical corrections may
justify an off-cycle Twain
release.

---

## 34. Development Environment

### 34.1. Overview

Twain's principal development
environment is Visual Studio
2026.

The development environment
supports:

- Solution management.
- Source code editing.
- Compilation.
- Debugging.
- Automated testing.
- Dependency management.
- Git integration.
- Application publishing.
- Diagnostic investigation.

### 34.2. Required Development Components

Applicable development components
may include:

- Visual Studio.
- .NET 10 SDK.
- Git.
- NuGet infrastructure.
- Required development workloads.
- Applicable Windows development components.
- Velopack development tools.
- Versioning tools.

Exact installation requirements
should be maintained in Twain's
Development Environment
documentation.

### 34.3. SDK Selection

Development environments should
use an SDK compatible with
Twain's repository configuration.

Where appropriate, global.json
may control SDK selection
and roll-forward behavior.

### 34.4. Local and Automated Consistency

Local development and automated
build environments should
remain appropriately consistent.

Relevant configuration includes:

- SDK version.
- Dependency versions.
- Build configuration.
- Language version.
- Target frameworks.
- Analyzer configuration.
- Runtime identifiers.

### 34.5. Development Environment Updates

Development environment updates
should be evaluated for:

- Compiler changes.
- SDK changes.
- Analyzer changes.
- Debugger changes.
- Dependency compatibility.
- Build configuration changes.
- Automated testing compatibility.

Development tooling updates
should remain distinguishable
from application functionality
changes where practical.

---

## 35. Framework Upgrade Procedure

### 35.1. Overview

Major .NET framework upgrades
should be treated as controlled
development activities.

### 35.2. Pre-upgrade Review

Before upgrading:

1. Identify the current framework.
2. Identify the proposed framework.
3. Review the support lifecycle.
4. Review applicable release notes.
5. Review documented breaking changes.
6. Review dependency compatibility.
7. Review development tooling requirements.
8. Review automated build requirements.
9. Review publishing requirements.
10. Establish a validated application baseline.
11. Identify applicable regression tests.
12. Establish a rollback approach.

### 35.3. Framework Configuration

Review and update applicable:

- Project target frameworks.
- SDK configuration.
- Language configuration.
- Framework references.
- Package references.
- Runtime identifiers.
- Build configuration.
- Publishing configuration.
- Continuous integration configuration.

### 35.4. Compilation Validation

Validate:

- Solution restoration.
- Solution compilation.
- Compiler diagnostics.
- Analyzer diagnostics.
- Dependency compatibility.
- Platform compatibility.

### 35.5. Automated Regression Testing

Execute the applicable
automated regression test
suite.

Investigate failures before
proceeding with production
distribution.

### 35.6. Functional Validation

Validate representative
application functionality,
including:

- Application startup.
- Authentication.
- Profile management.
- Article loading.
- Article editing.
- Find and Replace.
- General Fixes.
- Article Alerts.
- List generation.
- Reference processing.
- Custom modules.
- CAPTCHA handling.
- Processing cancellation.
- Configuration persistence.
- Application shutdown.

### 35.7. Distribution Validation

Validate:

- Application publishing.
- Required runtime components.
- Native dependencies.
- Application resources.
- Velopack packaging.
- Installer functionality.
- Existing application updating.
- Application version information.

### 35.8. Completion

Following successful validation:

- Commit the framework migration.
- Record significant compatibility changes.
- Update applicable documentation.
- Update development environment requirements.
- Update dependency documentation.
- Record known limitations.
- Preserve useful migration history.

---

## 36. Servicing and Dependency Upgrade Procedure

### 36.1. Overview

Routine servicing updates
generally require a smaller
validation scope than major
framework migrations.

However, servicing changes
should still be validated.

### 36.2. Pre-upgrade Review

Review:

- Current version.
- Proposed version.
- Security corrections.
- Reliability corrections.
- Compatibility changes.
- Known issues.
- Dependency requirements.

### 36.3. Incremental Updates

Unrelated dependency upgrades
should generally remain
separate where practical.

This supports:

- Improved change traceability.
- Improved regression investigation.
- Simplified rollback.
- Improved release documentation.

### 36.4. Validation

Validate the applicable:

- Dependency restoration.
- Solution compilation.
- Automated tests.
- Affected application functionality.
- Application publishing.
- Application distribution.

### 36.5. Documentation

Record meaningful dependency
and framework changes within
the applicable development
and release documentation.

---

## 37. Validation Checklists

### 37.1. Development Environment

- [ ] Required .NET SDK is installed.
- [ ] Visual Studio supports the target framework.
- [ ] Repository configuration is recognized.
- [ ] Dependencies restore successfully.
- [ ] Solution compiles successfully.
- [ ] Automated tests execute successfully.
- [ ] Applicable development tools are available.

### 37.2. Framework Migration

- [ ] Target frameworks are reviewed.
- [ ] Framework support lifecycle is reviewed.
- [ ] Breaking changes are reviewed.
- [ ] Dependencies are compatible.
- [ ] Compiler diagnostics are investigated.
- [ ] Analyzer diagnostics are investigated.
- [ ] Automated regression tests pass.
- [ ] Representative application functionality succeeds.
- [ ] Publishing succeeds.
- [ ] Installation succeeds.
- [ ] Existing application updating succeeds.

### 37.3. Asynchronous Processing

- [ ] Asynchronous operations are observed.
- [ ] Applicable cancellation tokens are propagated.
- [ ] Expected cancellation is handled appropriately.
- [ ] UI thread requirements are respected.
- [ ] Background exceptions are handled.
- [ ] Shared state is appropriately coordinated.
- [ ] Application shutdown remains reliable.

### 37.4. Resource Management

- [ ] Resource ownership is clear.
- [ ] Disposable resources are appropriately released.
- [ ] Event subscriptions are appropriately managed.
- [ ] Timers are appropriately managed.
- [ ] Network resources are appropriately managed.
- [ ] Temporary resources are appropriately cleaned up.
- [ ] Unnecessary object retention is avoided.

### 37.5. Dependency Management

- [ ] Direct dependencies are reviewed.
- [ ] Relevant transitive dependencies are reviewed.
- [ ] Dependency compatibility is verified.
- [ ] Security findings are investigated.
- [ ] Licensing requirements are considered.
- [ ] Unused dependencies are evaluated.
- [ ] Published application behavior remains correct.

### 37.6. Published Application

- [ ] Intended runtime identifier is selected.
- [ ] Intended deployment model is selected.
- [ ] Required runtime components are present.
- [ ] Required native dependencies are present.
- [ ] Required resources are present.
- [ ] Application starts successfully.
- [ ] Editor functionality succeeds.
- [ ] Custom module compilation succeeds.
- [ ] MediaWiki communication succeeds.
- [ ] Application updating succeeds.

### 37.7. Cross-platform Development

- [ ] Platform-specific dependencies are identified.
- [ ] Applicable platform-independent logic is isolated.
- [ ] File system assumptions are reviewed.
- [ ] Credential storage requirements are reviewed.
- [ ] Browser hosting requirements are reviewed.
- [ ] Native dependencies are reviewed.
- [ ] Applicable automated tests succeed.
- [ ] Platform-specific application behavior is validated.

---

## 38. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Target framework is not recognized. | Missing or incompatible SDK. | Review installed SDKs and project configuration. |
| Visual Studio cannot load a project. | Unsupported framework or tooling configuration. | Review Visual Studio and SDK compatibility. |
| Dependency restoration fails. | Package source or compatibility problem. | Review NuGet restoration diagnostics. |
| Compilation fails following an upgrade. | Breaking API or dependency change. | Review compiler errors and upstream migration guidance. |
| Unexpected compiler warnings appear. | Updated compiler or analyzer behavior. | Review diagnostic identifiers and applicable configuration. |
| Referenced assembly cannot be found. | Earlier build failure or dependency configuration problem. | Review preceding build and restoration results. |
| Application freezes during processing. | Blocking operation or UI thread contention. | Investigate asynchronous execution and thread behavior. |
| Stop does not interrupt processing. | Missing cancellation propagation. | Review operation boundaries and cancellation handling. |
| Background operation fails silently. | Unobserved task or inappropriate exception handling. | Review task ownership and diagnostic output. |
| Memory consumption increases continuously. | Retained references, caches, or dynamic assemblies. | Investigate managed heap and object retention. |
| Processing is unusually slow. | CPU, allocation, parsing, or external communication bottleneck. | Collect operation-specific performance measurements. |
| Network requests fail unexpectedly. | Authentication, timeout, DNS, or connection problem. | Review HTTP configuration and request diagnostics. |
| Configuration cannot be loaded. | Invalid data or schema incompatibility. | Review serialization and migration behavior. |
| Text processing produces incorrect characters. | Encoding or Unicode handling problem. | Review encoding and text processing assumptions. |
| Custom module compilation fails after publishing. | Compilation references are unavailable. | Review published assembly and reference resolution. |
| Application works in Debug but not Release. | Configuration, timing, or optimization difference. | Compare build configurations and runtime behavior. |
| Published application does not start. | Missing runtime resources or native dependencies. | Review publishing output and startup diagnostics. |
| Published application is unexpectedly large. | Runtime, dependency, resource, or publishing changes. | Compare published output with a known baseline. |
| Application fails on another operating system. | Platform-specific dependency or assumption. | Review framework targets and native dependencies. |
| Application update fails following a framework upgrade. | Packaging or runtime distribution incompatibility. | Review publishing and Velopack configuration. |

Troubleshooting should distinguish
framework defects from application
implementation, dependency,
configuration, environment, and
distribution problems.

---

## 39. Known Limitations and Considerations

Current .NET development
considerations include:

- Twain's principal distribution target
  remains Windows x64.
- Some components retain platform-specific
  requirements.
- Cross-platform presentation does not
  independently establish cross-platform
  application compatibility.
- Historical configuration migration
  remains necessary.
- Legacy plugin compatibility requires
  additional evaluation.
- Dynamic compilation introduces assembly
  loading and resource lifetime considerations.
- Custom modules are not security-sandboxed.
- Self-contained distribution increases
  application distribution size.
- Self-contained runtime servicing may
  require application republishing.
- Single-file publishing has compatibility
  considerations for dynamic loading and resources.
- Assembly trimming requires careful
  compatibility evaluation.
- Native AOT is not assumed compatible
  with Twain's dynamic compilation architecture.
- Automated tests do not replace installed
  application validation.
- Application performance requires measured
  investigation.
- Dependency and framework security require
  ongoing maintenance.

These considerations should be
reviewed as Twain continues
its modernization.

---

## 40. Future Improvements

The following improvements may
be considered during future
development cycles.

| ID | Improvement |
|----|-------------|
| NET-01 | Maintain an authoritative project target framework inventory. |
| NET-02 | Review remaining Windows-specific framework targets. |
| NET-03 | Isolate platform-specific dependencies. |
| NET-04 | Reduce unnecessary Windows Desktop framework dependencies. |
| NET-05 | Review shared build configuration opportunities. |
| NET-06 | Review SDK version management. |
| NET-07 | Review centralized package management opportunities. |
| NET-08 | Establish consistent dependency security reviews. |
| NET-09 | Improve dependency inventory documentation. |
| NET-10 | Remove verified unused dependencies. |
| NET-11 | Review remaining legacy framework APIs. |
| NET-12 | Continue incremental C# modernization. |
| NET-13 | Improve nullable reference type coverage. |
| NET-14 | Review remaining synchronous network operations. |
| NET-15 | Improve asynchronous operation boundaries. |
| NET-16 | Improve cancellation propagation. |
| NET-17 | Review background task ownership. |
| NET-18 | Improve resource lifetime management. |
| NET-19 | Review event subscription lifetime management. |
| NET-20 | Review HTTP client and handler lifetime management. |
| NET-21 | Improve authenticated session isolation. |
| NET-22 | Improve network error classification. |
| NET-23 | Review regular expression timeout coverage. |
| NET-24 | Evaluate generated regular expressions for stable patterns. |
| NET-25 | Evaluate allocation-conscious text processing. |
| NET-26 | Continue structured wikitext parser modernization. |
| NET-27 | Improve Unicode regression testing. |
| NET-28 | Review culture-sensitive processing behavior. |
| NET-29 | Improve wiki-specific language applicability. |
| NET-30 | Improve configuration schema migration. |
| NET-31 | Improve configuration recovery mechanisms. |
| NET-32 | Evaluate collectible custom module assembly contexts. |
| NET-33 | Improve dynamic compilation resource management. |
| NET-34 | Improve structured exception handling. |
| NET-35 | Improve diagnostic operation correlation. |
| NET-36 | Establish application startup measurements. |
| NET-37 | Establish article processing performance measurements. |
| NET-38 | Establish memory allocation baselines. |
| NET-39 | Evaluate cache effectiveness and lifetime management. |
| NET-40 | Establish published application size baselines. |
| NET-41 | Review publishing configuration effectiveness. |
| NET-42 | Evaluate ReadyToRun deployment trade-offs. |
| NET-43 | Evaluate trimming compatibility without functionality loss. |
| NET-44 | Improve runtime servicing procedures. |
| NET-45 | Improve published application smoke testing. |
| NET-46 | Expand platform-independent regression testing. |
| NET-47 | Evaluate Windows ARM64 compatibility. |
| NET-48 | Evaluate Linux application compatibility. |
| NET-49 | Evaluate macOS application compatibility. |
| NET-50 | Establish future framework upgrade evaluation procedures. |

These identifiers are local
documentation references.

They do not replace Twain's
formal development task register.

Implementation remains subject
to technical evaluation,
development priorities,
compatibility requirements,
and measured benefits.

The following related areas
remain separate development
workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Registry and legacy profile migration.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Custom module architecture modernization.
- Reference processing modernization.
- MediaWiki API modernization.
- Application diagnostic infrastructure.
- Application security improvements.
- Automated regression test expansion.

---

## 41. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Migration Strategy.
- Development Environment.
- Solution Inventory.
- Solution Architecture.
- Dependency Audit.
- Code Health Assessment.
- Change Control Log.
- Lessons Learned.
- Migration Assessment.
- Developer and Contributor Guide.
- Build, Packaging, and Release Procedures.
- Troubleshooting and Diagnostics Guide.
- Legacy Migration and Historical Documentation.

Related development documentation:

- [Avalonia](Avalonia.md)
- [Roslyn](Roslyn.md)
- [NUnit](NUnit.md)
- [Velopack](Velopack.md)
- [Nerdbank.GitVersioning](Nerdbank.GitVersioning.md)
- [WebView2](WebView2.md)
- [Monaco Editor](Monaco.md)
- [GitHub Actions](GitHubActions.md)
- [MediaWiki API](MediaWikiAPI.md)

External documentation:

- [.NET](https://dotnet.microsoft.com/)
- [.NET Documentation](https://learn.microsoft.com/dotnet/)
- [.NET Support Policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core)
- [.NET Runtime Repository](https://github.com/dotnet/runtime)
- [.NET SDK Repository](https://github.com/dotnet/sdk)
- [.NET CLI](https://learn.microsoft.com/dotnet/core/tools/)
- [C# Documentation](https://learn.microsoft.com/dotnet/csharp/)
- [Visual Basic Documentation](https://learn.microsoft.com/dotnet/visual-basic/)
- [NuGet Documentation](https://learn.microsoft.com/nuget/)
- [MSBuild Documentation](https://learn.microsoft.com/visualstudio/msbuild/)
- [.NET Application Publishing](https://learn.microsoft.com/dotnet/core/deploying/)
- [.NET Diagnostics](https://learn.microsoft.com/dotnet/core/diagnostics/)
- [.NET Garbage Collection](https://learn.microsoft.com/dotnet/standard/garbage-collection/)
- [.NET Asynchronous Programming](https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/)
- [.NET Globalization](https://learn.microsoft.com/dotnet/core/extensions/globalization)
- [.NET Assembly Loading](https://learn.microsoft.com/dotnet/core/dependency-loading/overview)
- [.NET Runtime Identifiers](https://learn.microsoft.com/dotnet/core/rid-catalog)
- [Target Frameworks](https://learn.microsoft.com/dotnet/standard/frameworks)

---

## 42. Document Maintenance

This document should be reviewed
whenever changes materially affect
Twain's .NET development,
execution, or distribution
environment.

Relevant changes include:

- Framework upgrades.
- SDK upgrades.
- Language version changes.
- Project architecture changes.
- Target framework changes.
- Dependency changes.
- Runtime configuration changes.
- Asynchronous processing changes.
- Resource management changes.
- Networking modernization.
- Serialization changes.
- Legacy technology removal.
- Cross-platform compatibility changes.
- Diagnostic infrastructure changes.
- Performance improvements.
- Publishing configuration changes.
- Distribution infrastructure changes.
- Security requirements.
- Development environment changes.

Documentation should distinguish
implemented functionality from
proposed improvements.

The repository project files,
source code, dependency
configuration, and workflow
definitions remain authoritative
for actual implementation details.

Historical information should
be retained where it provides
useful migration, compatibility,
troubleshooting, or architectural
context.

### 42.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial .NET development documentation covering framework migration, solution architecture, asynchronous processing, cancellation, networking, text processing, Unicode, dependency management, diagnostics, performance, cross-platform development, publishing, security, and framework maintenance. |
