
# Roslyn

## 1. Overview

Twain uses the Microsoft .NET Compiler Platform, commonly known as Roslyn, to provide dynamic compilation and execution of user-developed source code.

Roslyn replaces the legacy CodeDOM compilation infrastructure inherited from AutoWikiBrowser and provides support for modern .NET programming languages and compiler capabilities.

Within Twain, Roslyn is primarily used for:

- C# custom module compilation.
- Visual Basic custom module compilation.
- C# expression evaluation.
- Compilation diagnostics.
- Compilation reference management.
- Dynamic assembly generation and loading.

Roslyn provides the foundation for continued modernization of Twain's custom module and expression evaluation infrastructure.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | Microsoft .NET Compiler Platform (Roslyn) |
| Developer | Microsoft and the .NET community |
| Repository | https://github.com/dotnet/roslyn |
| Documentation | https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/ |
| Distribution | NuGet |
| License | MIT |
| Languages | C# and Visual Basic |
| Twain Target Framework | .NET 10 |
| Integration | Managed .NET assemblies |
| Previous Technology | CodeDOM |

### 2.1. NuGet Packages

The principal Roslyn packages associated with Twain's compilation infrastructure are:

| Package | Purpose |
|---------|---------|
| Microsoft.CodeAnalysis.Common | Shared compiler platform APIs, symbols, diagnostics, and compilation infrastructure. |
| Microsoft.CodeAnalysis.CSharp | C# syntax analysis and compilation. |
| Microsoft.CodeAnalysis.VisualBasic | Visual Basic syntax analysis and compilation. |

Some packages may be included as transitive dependencies rather than direct package references.

The authoritative package versions are maintained in the applicable project files or centralized package management configuration.

Package versions should be reviewed whenever Roslyn dependencies are upgraded.

### 2.2. Language Versions

Roslyn supports multiple versions of C# and Visual Basic.

The supported language version is determined by:

- The installed Roslyn package version.
- Compiler parse options.
- Twain compilation configuration.
- Available runtime and assembly references.

Twain's C# compilation infrastructure currently uses C# 14 language parsing.

Visual Basic language support is determined independently through the Visual Basic compiler configuration.

The Roslyn package version, language version, and target runtime version are related but distinct configuration values.

---

## 3. Licensing

Roslyn is distributed under the MIT License.

The upstream license is available at:

https://github.com/dotnet/roslyn/blob/main/License.txt

Twain must preserve applicable third-party copyright notices and license information when distributing Roslyn components.

Dependency upgrades should include a review of:

- Upstream licensing requirements.
- Copyright notices.
- Additional transitive dependency licenses.
- Applicable third-party notices included with Twain distributions.

The use of Roslyn does not change Twain's existing licensing obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser CodeDOM Implementation

The original AutoWikiBrowser application used CodeDOM-based compilation infrastructure to compile user-developed custom modules.

This implementation relied on technologies and types associated with the historical .NET Framework compilation model.

Examples include:

- CodeDomProvider.
- CSharpCodeProvider.
- VBCodeProvider.
- CompilerParameters.
- CompilerResults.
- CompilerError.
- CompilerErrorCollection.

The legacy implementation was designed around the capabilities and limitations of the original AutoWikiBrowser runtime environment.

### 4.2. Migration to Roslyn

Twain replaces CodeDOM compilation with Roslyn-based compilation services.

The objectives of this migration include:

- Supporting modern .NET versions.
- Supporting modern C# language features.
- Preserving Visual Basic custom module support.
- Improving compilation diagnostics.
- Reducing dependencies on legacy compilation infrastructure.
- Supporting future cross-platform development.
- Improving separation of compilation and execution responsibilities.
- Establishing a foundation for future custom module enhancements.

The migration is intended to preserve supported custom module behavior while modernizing the underlying implementation.

Historical CodeDOM compatibility identifiers may remain relevant to migration documentation and existing custom module compatibility assessments.

---

## 5. Twain Architecture

### 5.1. Project Responsibilities

Roslyn-related functionality is primarily associated with the following Twain projects.

| Project | Responsibility |
|---------|----------------|
| Twain.CustomModules | Custom module compilation, execution, and associated infrastructure. |
| Twain.Core | Shared application functionality, processing contracts, and integration with the article processing pipeline. |
| Twain.UI | Custom module configuration, expression evaluation interfaces, and presentation of compilation diagnostics. |
| Twain.Tests | Automated validation of compilation, diagnostics, expression evaluation, and custom module behavior. |

Compilation-specific functionality should generally reside within the custom module infrastructure rather than being directly implemented within user interface components.

Project responsibilities may continue to evolve as remaining legacy functionality is separated from Twain.Core.

### 5.2. Compilation Architecture

The general compilation workflow is:

1. Receive user-provided source code.
2. Determine the applicable programming language.
3. Prepare the source code for compilation.
4. Resolve required assembly references.
5. Configure language parsing options.
6. Parse the source code into a syntax tree.
7. Configure compilation options.
8. Create the Roslyn compilation.
9. Emit the compiled assembly.
10. Collect and translate compilation diagnostics.
11. Load the assembly when compilation succeeds.
12. Prepare the compiled functionality for execution.

The compilation process should remain separate from article processing and user interface presentation wherever practical.

### 5.3. Principal Components

The following components represent important areas of the current compilation infrastructure.

| Component | Responsibility |
|-----------|----------------|
| RoslynCompiler | Provides Roslyn-based source code compilation. |
| CustomModuleCompiler | Provides shared custom module compilation behavior and configuration. |
| CustomModuleCompilationReferences | Manages assembly references required for custom module compilation. |
| CustomModuleCompilationDiagnostics | Provides interpretation and formatting of compilation diagnostics. |
| CustomModuleState | Maintains custom module configuration and compilation-related state. |
| CSharpExpressionEvaluator | Provides compilation and evaluation of C# expressions. |

Component names and project locations should be reviewed when the compilation architecture is modified.

---

## 6. Compilation Process

### 6.1. Source Code Preparation

Custom module source code may be combined with application-provided source code before compilation.

This allows Twain to provide the surrounding structure required to integrate user-developed code with the article processing pipeline.

Source code preparation may include:

- Namespace declarations.
- Using or Imports statements.
- Class declarations.
- Method declarations.
- Required interfaces or contracts.
- Application-provided supporting code.

Source preparation should preserve the intended behavior of existing supported custom modules.

### 6.2. Syntax Trees

Roslyn parses source code into language-specific syntax trees.

C# source code is parsed using the C# compiler platform.

Visual Basic source code is parsed using the Visual Basic compiler platform.

Syntax trees represent the structure of source code and allow the compiler to identify syntax errors before or during compilation.

Language-specific parsing options should be configured explicitly where appropriate.

### 6.3. Compilation References

Dynamically compiled source code requires references to assemblies containing the types and functionality used by that code.

Compilation references may include:

- .NET runtime assemblies.
- Twain application assemblies.
- Assemblies exposing supported custom module contracts.
- Additional dependencies required by supported functionality.

Compilation references should be managed centrally.

Reference management should avoid:

- Unnecessary duplicate references.
- Invalid or unavailable assembly paths.
- Unintended dependencies on user interface assemblies.
- Hard-coded development environment paths.
- Unnecessary exposure of application implementation details.
- Platform-specific assumptions where practical.

Changes to Twain project names, assembly names, target frameworks, or deployment configuration may affect custom module compilation references.

### 6.4. Compilation Options

Compilation options determine how Roslyn processes and emits source code.

Relevant options may include:

- Output kind.
- Warning level.
- Optimization level.
- Language version.
- Diagnostic severity.
- Debug information.
- Assembly identity.

Twain's dynamic compilation infrastructure generates managed library assemblies rather than standalone executable applications.

Historical CodeDOM options should not be assumed to have equivalent behavior unless explicitly supported by the Roslyn implementation.

### 6.5. Assembly Emission

Roslyn emits successfully compiled source code into a managed assembly.

Twain currently supports emitting dynamically compiled assemblies into memory using a MemoryStream.

In-memory compilation avoids the requirement to create a permanent assembly file for each custom module compilation.

Compilation output should only be loaded when the compilation result indicates success.

### 6.6. Assembly Loading

Successfully emitted assemblies are loaded into the application runtime.

The current Roslyn compilation infrastructure uses the default AssemblyLoadContext to load compiled assemblies from memory.

Assemblies loaded into the default AssemblyLoadContext cannot be individually unloaded during the application session.

Repeated compilation may therefore retain previously loaded assemblies in memory.

Future improvements may introduce a collectible AssemblyLoadContext to support unloading superseded compiled modules.

Such changes require careful consideration of:

- Assembly references.
- Object lifetimes.
- Event subscriptions.
- Static state.
- Active module execution.
- Dependency resolution.
- Compatibility with existing custom modules.

---

## 7. Custom Modules

### 7.1. Overview

Custom modules allow users to extend Twain's article processing functionality using user-developed source code.

Supported programming languages include:

- C#.
- Visual Basic.

Custom modules are compiled through Roslyn and integrated into the article processing workflow.

### 7.2. Custom Module State

Custom module configuration and state may include:

- Source code.
- Selected programming language.
- Enabled or disabled status.
- Compilation status.
- Module usability.
- Compilation diagnostics.
- Compiled module instance.

A custom module should only be executed when it is enabled and has been successfully compiled.

Changes to source code or compilation configuration should invalidate any previously compiled result where appropriate.

### 7.3. Article Processing Integration

Custom modules may interact with article processing through the supported custom module contract.

Existing custom module behavior includes:

- Receiving article text.
- Returning modified article text.
- Providing an edit summary contribution.
- Requesting that an article be skipped.

The processing pipeline should respect the supported results returned by the custom module.

Compilation and execution failures should be handled without unnecessarily terminating the application.

### 7.4. Compatibility

Existing AutoWikiBrowser custom modules may require modification when used with Twain.

Potential compatibility considerations include:

- Renamed application assemblies.
- Renamed namespaces.
- Removed legacy APIs.
- Changes to available assembly references.
- Changes in .NET runtime behavior.
- Removed Windows Forms dependencies.
- Differences between CodeDOM and Roslyn compilation.
- Changes to application processing contracts.

Compatibility should be evaluated against supported custom module interfaces rather than unrestricted access to internal application implementation details.

### 7.5. Future Custom Module Enhancements

Potential future enhancements include:

- Multiple enabled custom modules.
- Configurable module execution order.
- Individual module summary contributions.
- Per-module execution diagnostics.
- Configurable module error handling.
- Configurable skip behavior.
- Optional automatic compilation during application initialization or login.
- Improved module lifecycle management.
- Improved compilation reference configuration.

These enhancements are managed through the custom module development workstream.

Their inclusion in this document does not indicate that they are currently implemented.

---

## 8. Expression Evaluation

### 8.1. Purpose

Expression evaluators provide a mechanism for testing programming expressions independently of the normal article processing workflow.

Expression evaluation can assist users with:

- Developing custom module logic.
- Testing language expressions.
- Testing string manipulation.
- Evaluating conditional expressions.
- Developing regular expression processing logic.
- Troubleshooting programming behavior.

### 8.2. C# Expression Evaluator

Twain provides a C# expression evaluator using the Roslyn compilation infrastructure.

The evaluator prepares user-provided expressions for compilation and executes the resulting compiled functionality.

Compilation and execution results are presented through the associated user interface.

The expression evaluator should reuse shared compilation services rather than maintain an independent compiler implementation.

### 8.3. Visual Basic Expression Evaluator

Visual Basic custom module compilation is supported through Roslyn.

A corresponding Visual Basic expression evaluator is planned to provide equivalent development assistance for Visual Basic users.

Until implemented, Visual Basic expression evaluation should be considered a future enhancement rather than an available application feature.

### 8.4. Expression Evaluation Limitations

Expression evaluation is not intended to provide a complete integrated development environment.

Supported functionality depends on:

- Expression preparation.
- Available assembly references.
- Compiler configuration.
- Supported language features.
- Application execution context.

Expressions may compile successfully but fail during execution.

Compilation success does not guarantee that an expression is safe, appropriate, or functionally correct.

---

## 9. Compilation Diagnostics

### 9.1. Diagnostic Information

Roslyn provides structured diagnostics describing compilation conditions.

Diagnostic information may include:

- Diagnostic identifier.
- Severity.
- Message.
- Source file.
- Line number.
- Column number.
- Source location.

Diagnostics should be retained in a structured form where practical.

User interface formatting should be separated from diagnostic collection.

### 9.2. Diagnostic Severity

| Severity | Description |
|----------|-------------|
| Hidden | A diagnostic normally not presented directly to the user. |
| Information | Informational compiler feedback. |
| Warning | A potential issue that may not prevent successful compilation. |
| Error | A condition that prevents successful compilation. |

Compiler warnings may be treated as errors when explicitly configured.

### 9.3. Diagnostic Presentation

Compilation diagnostics should provide sufficient information for users to identify and correct source code problems.

Where available, displayed diagnostics should include:

- Line number.
- Column number.
- Diagnostic identifier.
- Severity.
- Diagnostic message.

Application-generated source code wrappers may affect reported line numbers.

Future improvements should consider mapping diagnostic locations back to the original user-provided source code.

### 9.4. Compilation and Execution Errors

Compilation errors and execution errors represent different conditions.

| Error Type | Description |
|------------|-------------|
| Compilation Error | Source code could not be successfully compiled. |
| Assembly Loading Error | A compiled assembly could not be loaded into the runtime. |
| Initialization Error | A compiled module could not be initialized. |
| Execution Error | Compiled code encountered an error during execution. |
| Reference Error | A required assembly or type could not be resolved. |

These conditions should be distinguishable within application diagnostics and user-facing error messages.

---

## 10. Security Considerations

### 10.1. Trusted Source Code

Custom modules and expressions contain executable programming code.

Roslyn is a compiler platform and does not provide a security sandbox for dynamically compiled code.

Users should only compile and execute source code that they understand and trust.

Source code obtained from external websites, repositories, or other users should be reviewed before execution.

### 10.2. Application Permissions

Dynamically compiled code executes within the application process and may have access to resources available to that process.

Depending on the code and execution environment, this may include:

- Local files.
- Network resources.
- Application state.
- Environment variables.
- Operating system functionality.
- Accessible application services.
- Authentication-related information.
- Other loaded assemblies.

MediaWiki permissions restrict operations performed through the wiki but do not restrict arbitrary local code execution.

### 10.3. Compilation References and Isolation

Restricting compilation references may reduce accidental dependencies but does not constitute a reliable security boundary.

The following mechanisms should not be considered security sandboxes:

- Namespace restrictions.
- Source code wrappers.
- Assembly reference restrictions.
- Compiler diagnostics.
- AssemblyLoadContext.
- Exception handling.
- Cancellation tokens.

Collectible assembly loading provides lifecycle management rather than security isolation.

### 10.4. Future Isolation

Future custom module architecture may evaluate stronger isolation mechanisms where appropriate.

Potential approaches include:

- Separate execution processes.
- Explicit interprocess communication contracts.
- Restricted execution environments.
- Operating system security controls.
- Execution resource limits.
- Explicit module capability declarations.

Any future isolation mechanism must be evaluated against compatibility, performance, usability, and security requirements.

---

## 11. Performance and Resource Management

### 11.1. Compilation Performance

Dynamic compilation may consume significant processing time and memory depending on:

- Source code complexity.
- Number of compilation references.
- Compiler configuration.
- Number of compilation operations.
- Runtime environment.
- Available system resources.

Compilation should not be unnecessarily repeated when the source code and applicable compilation configuration have not changed.

### 11.2. Assembly Lifetime

Dynamically compiled assemblies may remain loaded for the duration of the application session.

Repeated recompilation may increase application memory consumption.

Assembly lifetime management should be considered when evaluating:

- Custom module recompilation.
- Expression evaluation.
- Multiple custom modules.
- Long-running application sessions.
- Collectible assembly loading.

### 11.3. User Interface Responsiveness

Compilation operations should avoid unnecessarily blocking the user interface thread.

Where appropriate, compilation should support:

- Background execution.
- Progress indication.
- Cooperative cancellation.
- Clear reporting of compilation state.
- Safe synchronization with user interface components.

Cancellation of compilation and cancellation of arbitrary compiled code execution are separate concerns.

### 11.4. Performance Investigation

Potential Roslyn performance improvements should be supported by measurable evidence.

Relevant measurements may include:

- Initial compilation duration.
- Subsequent compilation duration.
- Assembly reference preparation duration.
- Expression evaluation duration.
- Memory consumption.
- Loaded assembly counts.
- Repeated compilation behavior.

Performance investigations and optimizations are managed through the dedicated Twain performance workstream.

---

## 12. Build and Distribution

### 12.1. Build Integration

Roslyn dependencies are restored through the normal NuGet package restoration process.

Roslyn-related components should compile successfully through:

- Visual Studio.
- The .NET command-line interface.
- GitHub Actions.
- Supported Twain build configurations.

Compilation functionality should not depend on Visual Studio being installed on the end user's computer.

### 12.2. Runtime Distribution

Roslyn assemblies required by Twain must be included in the published application distribution.

The exact distribution layout depends on the applicable .NET publishing configuration.

Distribution verification should consider:

- Self-contained deployment.
- Framework-dependent deployment, where applicable.
- Single-file deployment.
- Runtime assembly resolution.
- Compilation reference resolution.
- Application installation and updating.

### 12.3. Published Application Verification

Successful compilation within Visual Studio does not guarantee successful dynamic compilation in a published application.

Published builds should be tested independently.

Particular attention should be given to assembly reference resolution because assembly locations and availability may differ between development and published environments.

### 12.4. Distribution Size

Roslyn and its associated dependencies contribute to the overall application distribution size.

Dependency removal, trimming, or other size optimization must not compromise dynamic compilation functionality.

Published application size optimization is managed through a separate development workstream.

---

## 13. Upgrade Procedure

Roslyn dependencies should be upgraded incrementally and independently of unrelated architectural changes where practical.

### 13.1. Pre-upgrade Review

Before upgrading:

1. Identify the currently installed Roslyn package versions.
2. Review upstream release notes.
3. Review known issues and breaking changes.
4. Review supported target frameworks.
5. Review supported language versions.
6. Review dependency changes.
7. Review applicable security advisories.
8. Review licensing and third-party notices.
9. Establish a known working build and test baseline.

### 13.2. Dependency Update

1. Update the applicable NuGet package references.
2. Keep related Roslyn package versions compatible.
3. Restore NuGet packages.
4. Review direct and transitive dependency changes.
5. Rebuild the Twain solution.
6. Resolve compilation errors.
7. Review new compiler warnings.
8. Run the automated test suite.

### 13.3. Functional Validation

After updating Roslyn:

1. Compile a valid C# custom module.
2. Compile a valid Visual Basic custom module.
3. Compile invalid source code and verify diagnostics.
4. Execute a custom module that modifies article text.
5. Verify custom module edit summary behavior.
6. Verify custom module skip behavior.
7. Verify disabled module behavior.
8. Test the C# expression evaluator.
9. Verify compilation reference resolution.
10. Verify repeated compilation behavior.
11. Verify application error handling.
12. Verify the published application.

### 13.4. Completion

After successful validation:

- Update relevant documentation.
- Update applicable third-party notices.
- Record the dependency upgrade in release documentation.
- Commit the dependency changes separately where practical.
- Retain the ability to revert the upgrade if regressions are identified.

---

## 14. Regression Testing

### 14.1. Automated Testing

Automated tests should cover supported compilation and execution behavior.

| Test Area | Expected Result |
|-----------|-----------------|
| Valid C# source code | Compilation succeeds. |
| Invalid C# source code | Compilation fails with appropriate diagnostics. |
| Valid Visual Basic source code | Compilation succeeds. |
| Invalid Visual Basic source code | Compilation fails with appropriate diagnostics. |
| Compilation warnings | Warnings are reported according to compiler configuration. |
| Missing assembly references | Compilation fails with appropriate diagnostics. |
| Diagnostic formatting | Diagnostic identifiers, messages, and locations are preserved where available. |
| C# expression evaluation | Valid supported expressions return the expected result. |
| Invalid expression | Compilation or execution errors are reported appropriately. |
| Article text modification | The custom module returns the expected modified text. |
| Edit summary contribution | The custom module summary is preserved. |
| Skip behavior | The processing pipeline respects the module skip result. |
| Disabled module | The module is not executed. |
| Execution exception | The exception is handled through the applicable error handling mechanism. |

The table describes desired regression coverage and does not imply that every listed test is currently implemented.

### 14.2. Manual Validation Checklist

The following checklist should be used when changes materially affect Roslyn or custom module infrastructure.

- [ ] The Twain solution builds successfully.
- [ ] All automated tests pass.
- [ ] C# custom modules compile successfully.
- [ ] Visual Basic custom modules compile successfully.
- [ ] Invalid source code produces understandable diagnostics.
- [ ] Compilation warnings are displayed appropriately.
- [ ] Custom modules modify article text as expected.
- [ ] Custom module edit summaries are preserved.
- [ ] Custom module skip behavior operates correctly.
- [ ] Disabled custom modules are not executed.
- [ ] Modified source code can be recompiled.
- [ ] The C# expression evaluator operates correctly.
- [ ] Runtime execution errors are handled appropriately.
- [ ] Application settings and module configuration remain compatible.
- [ ] The published application supports custom module compilation.
- [ ] The installed application supports custom module compilation.
- [ ] No unrelated application functionality has regressed.

---

## 15. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| C# source code fails to compile. | Invalid syntax or unsupported language features. | Review compiler diagnostics and language configuration. |
| Visual Basic source code fails to compile. | Invalid syntax or incorrect language configuration. | Verify the selected language and Visual Basic compiler options. |
| Required types cannot be resolved. | Missing compilation references or renamed namespaces. | Review CustomModuleCompilationReferences and applicable assembly names. |
| Compilation succeeds but execution fails. | Runtime exception or incompatible module behavior. | Review execution diagnostics and module contracts. |
| Compilation works in Visual Studio but not in a published build. | Assembly reference or deployment differences. | Review runtime assembly resolution and publish configuration. |
| Diagnostic line numbers appear incorrect. | Application-generated source code wrappers. | Review source preparation and diagnostic location mapping. |
| Previously compiled behavior remains active. | Stale compilation state or module instance. | Review compilation invalidation and module lifecycle management. |
| Memory consumption increases after repeated compilation. | Previously compiled assemblies remain loaded. | Review assembly lifetime and AssemblyLoadContext behavior. |
| The application becomes unresponsive during compilation. | Compilation is blocking the user interface thread. | Review compilation scheduling and thread synchronization. |
| A legacy AWB custom module fails to compile. | Removed APIs, renamed assemblies, or incompatible dependencies. | Review migration requirements and supported custom module interfaces. |

Troubleshooting should distinguish compiler problems from application integration, assembly loading, and runtime execution problems.

---

## 16. Known Limitations

Current limitations and architectural considerations include:

- Dynamically compiled code is not sandboxed.
- Assemblies loaded into the default AssemblyLoadContext cannot be individually unloaded.
- Repeated compilation may retain previously loaded assemblies.
- Legacy AutoWikiBrowser custom modules may require modification.
- Compilation reference resolution may differ between development and published environments.
- Compiler diagnostic locations may include application-generated source code.
- Visual Basic expression evaluation is not currently implemented.
- Compilation success does not guarantee successful runtime execution.
- Cross-platform compilation compatibility requires validation against supported deployment environments.

These limitations should be reviewed as the compilation infrastructure evolves.

---

## 17. Future Improvements

The following improvements may be considered during future development cycles.

| ID | Improvement |
|----|-------------|
| ROS-01 | Complete separation of compilation-specific responsibilities into the appropriate custom module infrastructure. |
| ROS-02 | Implement a Visual Basic expression evaluator. |
| ROS-03 | Improve diagnostic source location mapping. |
| ROS-04 | Improve compilation reference discovery and validation. |
| ROS-05 | Evaluate collectible AssemblyLoadContext support. |
| ROS-06 | Evaluate compilation result caching and invalidation. |
| ROS-07 | Improve background compilation and cancellation support. |
| ROS-08 | Expand compilation and execution diagnostics. |
| ROS-09 | Evaluate portable PDB emission when debug information is enabled. |
| ROS-10 | Expand automated compilation regression coverage. |
| ROS-11 | Improve compatibility reporting for legacy custom modules. |
| ROS-12 | Validate compilation across supported operating systems and deployment configurations. |
| ROS-13 | Evaluate stronger custom module execution isolation. |
| ROS-14 | Evaluate resource management for repeated expression evaluation. |

These identifiers are local documentation references and do not replace the project's formal development task register.

Implementation is subject to development priorities, architectural review, and compatibility requirements.

The following related areas remain separate development workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Custom module pipeline enhancements.

---

## 18. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
- Custom Module Development Guide.
- Build, Packaging, and Release Procedures.
- Troubleshooting and Diagnostics Guide.
- Keyboard Shortcut Map.

Related development documentation:

- [Monaco Editor](Monaco.md)

External documentation:

- [Roslyn GitHub Repository](https://github.com/dotnet/roslyn)
- [Roslyn Releases](https://github.com/dotnet/roslyn/releases)
- [.NET Compiler Platform SDK](https://learn.microsoft.com/dotnet/csharp/roslyn-sdk/)
- [Microsoft.CodeAnalysis.Common](https://www.nuget.org/packages/Microsoft.CodeAnalysis.Common)
- [Microsoft.CodeAnalysis.CSharp](https://www.nuget.org/packages/Microsoft.CodeAnalysis.CSharp)
- [Microsoft.CodeAnalysis.VisualBasic](https://www.nuget.org/packages/Microsoft.CodeAnalysis.VisualBasic)
- [Understanding AssemblyLoadContext](https://learn.microsoft.com/dotnet/core/dependency-loading/understanding-assemblyloadcontext)
- [Roslyn License](https://github.com/dotnet/roslyn/blob/main/License.txt)

---

## 19. Document Maintenance

This document should be reviewed whenever changes materially affect Twain's Roslyn integration.

Relevant changes include:

- Roslyn dependency upgrades.
- Supported programming language changes.
- Compilation option changes.
- Compilation reference changes.
- Custom module architecture changes.
- Expression evaluator changes.
- Assembly loading changes.
- Diagnostic infrastructure changes.
- Target framework changes.
- Build or deployment configuration changes.
- Security or execution isolation changes.

The document should distinguish implemented functionality from proposed or planned improvements.

Historical information should be retained where it provides useful migration or compatibility context.

### 19.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial Roslyn development documentation following the migration from CodeDOM and modernization of custom module compilation. |
