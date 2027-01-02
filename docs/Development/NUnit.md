
# NUnit

## 1. Overview

Twain uses NUnit as its primary automated testing framework.

NUnit provides the infrastructure used to validate application
behavior, identify regressions, and support the incremental
modernization of Twain.

Automated testing is a fundamental part of the Twain development
process and supports the continued improvement of application
functionality, architecture, reliability, and maintainability.

Within Twain, NUnit is used to validate areas including:

- Wikitext parsing.
- Article processing.
- General Fixes.
- Article Alerts.
- Reference parsing and processing.
- Wikilink analysis.
- Redirect resolution.
- Regular expressions.
- Find and Replace.
- List generation and management.
- Custom module compilation.
- Expression evaluation.
- MediaWiki API communication.
- CAPTCHA handling.
- Application configuration.
- Profile management.
- Application state management.
- Regression behavior.

Automated tests should be maintained alongside the application
functionality they validate.

---

## 2. Dependency Information

| Property | Value |
|----------|-------|
| Dependency | NUnit |
| Developer | NUnit Project and contributor community |
| Website | https://nunit.org/ |
| Documentation | https://docs.nunit.org/ |
| Repository | https://github.com/nunit/nunit |
| Distribution | NuGet |
| License | MIT |
| Twain Target Framework | .NET 10 |
| Testing Framework Generation | NUnit 4 |
| Primary Test Project | Twain.Tests |

### 2.1. NuGet Packages

The principal packages associated with NUnit-based testing include:

| Package | Purpose |
|---------|---------|
| NUnit | Core automated testing framework. |
| NUnit3TestAdapter | Enables NUnit test discovery and execution through compatible .NET test infrastructure, including NUnit 4 tests. |
| NUnit.Analyzers | Provides static analysis of NUnit test code and testing practices. |
| Microsoft.NET.Test.Sdk | Provides .NET test discovery and execution infrastructure. |

Additional packages may be used for specialized testing requirements.

The authoritative package list and installed versions are maintained
in the applicable project files or centralized package management
configuration.

Despite its name, NUnit3TestAdapter supports compatible NUnit 4
test suites.

### 2.2. Development Environment

Twain automated tests may be developed and executed using:

- Visual Studio.
- Visual Studio Test Explorer.
- The .NET command-line interface.
- GitHub Actions.
- Compatible automated test execution environments.

Test execution should not depend exclusively on a particular
developer's local environment.

---

## 3. Licensing

NUnit is distributed under the MIT License.

The upstream license is available through the NUnit repository:

https://github.com/nunit/nunit

Associated testing packages may have separate licensing requirements.

Dependency reviews should consider:

- NUnit framework licensing.
- Test adapter licensing.
- Analyzer licensing.
- Test infrastructure licensing.
- Additional testing dependency licensing.
- Applicable copyright and attribution requirements.

Testing dependencies should generally remain development dependencies
and should not be unnecessarily included in the distributed
Twain application.

The use of NUnit does not change Twain's existing licensing
and attribution obligations.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Unit Tests

The original AutoWikiBrowser solution included an automated
test project used to validate existing application functionality.

The historical test suite provided important regression coverage
for functionality including:

- Wikitext processing.
- Regular expressions.
- General article corrections.
- Reference processing.
- Template handling.
- Find and Replace.
- Wiki-specific processing behavior.

These tests established an important behavioral baseline for
the modernization of AutoWikiBrowser.

### 4.2. Migration to Modern .NET

During the modernization of AutoWikiBrowser, the existing
automated test infrastructure was migrated to support modern
.NET development.

The migration included:

- Updating project configuration.
- Updating testing dependencies.
- Resolving obsolete testing APIs.
- Updating assertion syntax.
- Addressing compiler diagnostics.
- Addressing NUnit analyzer diagnostics.
- Restoring existing regression coverage.
- Expanding coverage for modernized functionality.

### 4.3. Migration to NUnit 4

Twain uses NUnit 4 as the current generation of its primary
automated testing framework.

The migration to NUnit 4 supports continued development using
modern .NET frameworks and current testing infrastructure.

New tests should generally use NUnit's constraint-based
assertion model.

### 4.4. Preservation of Historical Tests

Existing AutoWikiBrowser tests remain valuable where they
validate behavior that continues to be supported by Twain.

Historical tests should not be removed solely because:

- Their original implementation predates Twain.
- They reference historical terminology.
- The associated functionality has been refactored.
- The original source code has been reorganized.
- The test was written for an earlier .NET version.

Tests should be updated, replaced, or removed when their
associated behavioral requirements materially change.

Historical copyright and attribution information should
be preserved where applicable.

---

## 5. Twain Test Architecture

### 5.1. Project Responsibilities

The primary automated testing project is Twain.Tests.

| Project | Testing Responsibility |
|---------|------------------------|
| Twain.Core | Core processing, parsing, wiki communication, and shared application behavior. |
| Twain.CustomModules | Custom module compilation, execution, and expression evaluation. |
| Twain.Diagnostics | Diagnostic collection, formatting, and associated behavior. |
| Twain.UI | Presentation state, ViewModels, commands, and applicable user interface behavior. |
| Twain.Desktop | Application initialization and hosting behavior where practical. |
| Twain.Tests | Automated tests validating supported application behavior. |

Production projects should not introduce unnecessary dependencies
on the automated testing project.

### 5.2. Test Organization

Tests should be organized according to the functionality
they validate.

Where practical, test organization should reflect the
associated production architecture.

An illustrative test project structure is:

    Twain.Tests/
        Alerts/
        Api/
        CustomModules/
        Diagnostics/
        GeneralFixes/
        Lists/
        Parsing/
        Profiles/
        References/
        Redirects/
        Settings/
        Wikilinks/

This structure represents organizational guidance rather
than an authoritative inventory of current directories.

The actual project structure may evolve as functionality
is modernized and responsibilities are reorganized.

### 5.3. Test Independence

Individual tests should be independently executable.

Tests should not unnecessarily depend on:

- The execution order of other tests.
- State established by unrelated tests.
- A particular developer's configuration.
- Existing local application settings.
- Saved authentication credentials.
- External wiki availability.
- Previous application execution.

Shared test infrastructure should provide predictable
initialization and cleanup.

### 5.4. Production Code Testability

Production components should be designed to support
automated validation where practical.

Testability may be improved through:

- Explicit dependencies.
- Clearly defined interfaces.
- Separation of concerns.
- Predictable input and output behavior.
- Controlled application state.
- Limited reliance on global state.
- Separation of network communication from processing logic.
- Separation of presentation from domain functionality.

Testability should be considered when modernizing
legacy application components.

---

## 6. Types of Automated Tests

### 6.1. Unit Tests

Unit tests validate individual units of application behavior.

Examples include:

- Parsing a reference opening tag.
- Resolving a wikilink target.
- Evaluating an article alert.
- Applying an individual General Fix.
- Formatting an edit summary.
- Validating a configuration value.
- Interpreting a compiler diagnostic.

Unit tests should generally be fast, deterministic, and
independent of external services.

### 6.2. Integration Tests

Integration tests validate interactions between multiple
components or external systems.

Examples may include:

- Article processing pipeline integration.
- Profile metadata and credential storage integration.
- Custom module compilation and execution.
- API request construction and response handling.
- Configuration serialization and persistence.
- Application service interactions.

Integration tests may require additional setup or
environment-specific resources.

### 6.3. Regression Tests

Regression tests validate behavior associated with
previously identified defects or compatibility requirements.

When correcting a defect, a regression test should be
added where practical to demonstrate that the corrected
behavior remains supported.

Regression tests are particularly important when modifying:

- Historical AutoWikiBrowser processing behavior.
- General Fixes.
- Reference handling.
- Wikitext parsing.
- MediaWiki API communication.
- Custom module compatibility.
- Application settings persistence.

### 6.4. Parameterized Tests

Parameterized tests validate the same behavior using
multiple input values or configurations.

They are particularly useful for:

- Regular expressions.
- Wikitext syntax variations.
- Reference attributes.
- Date formats.
- Language-specific processing.
- API response variations.
- Configuration combinations.

Parameterized tests should remain understandable and
provide sufficient information to identify failing cases.

### 6.5. Platform-specific Tests

Some functionality depends on operating system capabilities.

Examples include:

- Windows credential storage.
- Windows Registry compatibility.
- Operating system notifications.
- Platform-specific file system behavior.

Platform-specific tests should identify their environmental
requirements explicitly.

They should not unnecessarily prevent platform-independent
tests from executing.

### 6.6. User Interface Tests

User interface testing may include:

- ViewModel behavior.
- Command availability.
- Presentation state.
- Data binding validation.
- Dialog behavior.
- Workspace state.
- Control initialization.

Graphical user interface testing may require additional
infrastructure beyond the standard NUnit test framework.

Avalonia-specific testing considerations are documented
separately in Avalonia.md.

---

## 7. NUnit Attributes

NUnit provides attributes used to identify tests and
configure their execution.

### 7.1. Common Attributes

| Attribute | Purpose |
|-----------|---------|
| TestFixture | Identifies a class containing tests. |
| Test | Identifies an individual test method. |
| TestCase | Supplies parameters for an individual test case. |
| TestCaseSource | Supplies test cases from an associated data source. |
| SetUp | Executes initialization before each applicable test. |
| TearDown | Executes cleanup after each applicable test. |
| OneTimeSetUp | Executes initialization before tests in the applicable fixture or scope. |
| OneTimeTearDown | Executes cleanup after tests in the applicable fixture or scope. |
| Category | Associates a test with a named classification. |
| Description | Provides additional descriptive information. |
| Ignore | Prevents normal execution of a test for a documented reason. |
| Explicit | Requires explicit selection before normal execution. |
| NonParallelizable | Prevents a test or fixture from running concurrently with other tests. |
| Parallelizable | Allows applicable tests to participate in parallel execution. |
| Platform | Restricts test execution according to platform requirements. |

Additional attributes are available through NUnit.

Attributes should be selected according to the actual
requirements of the associated tests.

### 7.2. Test Categories

Test categories may be used to distinguish different
testing requirements.

Potential categories include:

| Category | Purpose |
|----------|---------|
| Unit | Tests validating individual units of behavior. |
| Integration | Tests validating interactions between components. |
| Regression | Tests associated with historical defects. |
| PlatformSpecific | Tests requiring a particular operating system. |
| Network | Tests requiring network communication. |
| Performance | Tests associated with performance measurements. |
| UI | Tests associated with presentation behavior. |

These categories represent potential organizational
conventions and should not be assumed to be implemented
throughout the current test suite.

### 7.3. Ignored and Explicit Tests

Tests should not be ignored simply to obtain a successful
test result.

Ignored or explicit tests should include an understandable
reason identifying:

- The associated limitation.
- The environmental requirement.
- The unresolved defect.
- The reason normal execution is inappropriate.

Where applicable, the reason should reference a related
development task or issue.

---

## 8. Assertions

### 8.1. Constraint-based Assertions

New Twain tests should generally use NUnit's
constraint-based assertion syntax.

Example:

```csharp
Assert.That(actual, Is.EqualTo(expected));
```

Constraint-based assertions provide a consistent and
expressive approach to validating test results.

### 8.2. Common Assertions

| Assertion | Purpose |
|-----------|---------|
| Is.EqualTo | Validates equality. |
| Is.Not.EqualTo | Validates inequality. |
| Is.True | Validates a true Boolean value. |
| Is.False | Validates a false Boolean value. |
| Is.Null | Validates a null value. |
| Is.Not.Null | Validates a non-null value. |
| Is.Empty | Validates an empty value or collection. |
| Is.Not.Empty | Validates a non-empty value or collection. |
| Is.GreaterThan | Validates that a value exceeds another value. |
| Is.LessThan | Validates that a value is below another value. |
| Is.InRange | Validates that a value falls within a specified range. |
| Does.Contain | Validates that content contains an expected value. |
| Does.Not.Contain | Validates that content does not contain a specified value. |
| Does.StartWith | Validates an expected starting value. |
| Does.EndWith | Validates an expected ending value. |
| Is.EquivalentTo | Validates equivalent collection contents without requiring identical ordering. |
| Is.Ordered | Validates collection ordering. |
| Throws.TypeOf | Validates an exact exception type. |
| Throws.InstanceOf | Validates an exception type or derived type. |

Assertions should accurately represent the behavior
being validated.

### 8.3. Exact Text Comparisons

Exact text comparisons are particularly important in
Twain because many processing operations modify wikitext.

Example:

```csharp
Assert.That(result, Is.EqualTo(expected));
```

Exact comparisons help detect unintended modifications
to:

- Whitespace.
- Punctuation.
- Capitalization.
- Template parameters.
- Reference attributes.
- Wikilink formatting.
- Comments.
- Protected content.
- Unrelated article sections.

Substring assertions should not replace exact comparisons
when preservation of the complete output is important.

### 8.4. Multiple Assertions

Related assertions may be grouped using NUnit's supported
multiple assertion infrastructure.

Example:

```csharp
Assert.Multiple(() =>
{
    Assert.That(result.Name, Is.EqualTo("example"));
    Assert.That(result.Group, Is.EqualTo("notes"));
    Assert.That(result.IsSelfClosing, Is.True);
});
```

Multiple assertions are useful when validating several
properties of a single result.

They should not be used to combine unrelated test cases
into a single test.

The applicable multiple assertion API should be selected
according to the installed NUnit version.

### 8.5. Exception Assertions

Expected exceptions should be validated explicitly.

Example:

```csharp
Assert.That(
    () => Parse(null!),
    Throws.TypeOf<ArgumentNullException>());
```

Exception tests should validate the intended exception
behavior rather than simply accepting any exception.

### 8.6. Legacy Assertions

Historical tests may use assertion syntax associated
with earlier NUnit versions.

Legacy assertion syntax should be modernized where
appropriate when modifying the associated tests.

Existing working tests do not need to be rewritten
solely for stylistic consistency unless required by
framework compatibility or analyzer diagnostics.

---

## 9. Test Naming and Structure

### 9.1. Test Naming

Test names should describe the behavior being validated.

A recommended naming convention is:

    Method_Condition_ExpectedResult

Examples:

    Parse_ValidNamedReference_ReturnsReferenceName
    Parse_UnclosedReference_ReturnsIncompleteResult
    Resolve_MissingPage_ReturnsMissingStatus
    Evaluate_DisabledAlert_DoesNotReturnAlert
    Compile_InvalidSource_ReturnsDiagnostics

Shorter names may be appropriate when the expected
behavior remains clear.

Test names should describe observable behavior rather
than unnecessary implementation details.

### 9.2. Arrange, Act, Assert

Tests should generally follow the Arrange, Act, Assert
structure.

| Stage | Purpose |
|-------|---------|
| Arrange | Establish the required input, dependencies, and initial state. |
| Act | Execute the functionality being validated. |
| Assert | Validate the resulting behavior. |

Example:

```csharp
[Test]
public void Normalize_EmptyInput_ReturnsEmptyString()
{
    // Arrange
    string input = string.Empty;

    // Act
    string result = Normalize(input);

    // Assert
    Assert.That(result, Is.Empty);
}
```

Explicit comments are optional when the test structure
is already clear.

The example is illustrative and does not identify a
specific current Twain production method.

### 9.3. Single Behavioral Responsibility

Individual tests should generally validate one clearly
defined behavior.

Tests may contain multiple assertions when those
assertions validate related aspects of the same result.

Unrelated behaviors should be separated into
independently identifiable tests.

### 9.4. Test Readability

Tests should be understandable without requiring
extensive investigation of unrelated test infrastructure.

Readability considerations include:

- Descriptive test names.
- Meaningful variable names.
- Clearly identifiable input.
- Clearly identifiable expected output.
- Limited unnecessary abstraction.
- Appropriate comments for complex cases.
- Explicit configuration where relevant.

Test readability is particularly important when
documenting historical defects and processing rules.

---

## 10. Parameterized Testing

### 10.1. TestCase

TestCase allows multiple inputs to be evaluated using
a shared test method.

Example:

```csharp
[TestCase("", 0)]
[TestCase("example", 7)]
[TestCase("Twain", 5)]
public void TextLength_ReturnsExpectedLength(
    string input,
    int expected)
{
    Assert.That(input.Length, Is.EqualTo(expected));
}
```

Parameterized tests should be used where multiple
inputs represent the same behavioral requirement.

### 10.2. TestCaseSource

TestCaseSource is useful when test inputs are too
complex or extensive to be represented clearly through
individual TestCase attributes.

Example applications include:

- Complex reference markup.
- Multiline wikitext.
- Multiple template parameters.
- Structured API responses.
- Multiple processing configurations.
- Language-specific processing rules.

Test case sources should remain deterministic and
should not unnecessarily depend on external resources.

### 10.3. Boundary Conditions

Parameterized tests should consider relevant boundary
conditions.

Examples include:

- Empty input.
- Minimum supported input.
- Maximum supported input.
- Missing values.
- Duplicate values.
- Unexpected whitespace.
- Unusual capitalization.
- Unicode characters.
- Malformed syntax.
- Unsupported syntax.
- Incomplete structures.

Boundary conditions should be selected according to
the actual behavior of the component being tested.

---

## 11. Wikitext and Processing Tests

### 11.1. Overview

Wikitext processing represents one of the most important
areas of Twain regression testing.

Automated corrections must not unintentionally modify
unrelated article content.

Tests should validate both the intended transformation
and preservation of unaffected content.

### 11.2. Positive Tests

Positive tests validate conditions where an operation
is expected to modify content or identify a result.

Examples include:

- Correcting malformed reference markup.
- Detecting an applicable article alert.
- Normalizing an eligible date range.
- Identifying a redirect.
- Applying an enabled General Fix.
- Matching an applicable Find and Replace rule.

### 11.3. Negative Tests

Negative tests validate conditions where an operation
should not modify content or produce a result.

Examples include:

- Valid reference markup.
- Disabled General Fixes.
- Disabled article alerts.
- Unsupported wiki configurations.
- Protected wikitext regions.
- Already normalized content.
- Text that resembles markup but is not applicable.

Negative tests are as important as positive tests.

### 11.4. Protected Content

Processing tests should consider protected regions
where applicable.

Examples include:

- HTML comments.
- Nowiki tags.
- Preformatted content.
- Source tags.
- Syntax highlighting tags.
- Other feature-specific protected regions.

The applicable protected-region behavior may vary
according to the processing operation.

### 11.5. Preservation of Original Content

Non-destructive parsing components should not modify
the original source text.

Processing components should preserve unrelated content
unless an explicitly enabled operation requires a change.

Tests should validate preservation of:

- Unknown attributes.
- Attribute ordering where relevant.
- Original capitalization where relevant.
- Whitespace.
- Comments.
- Nested structures.
- Unrecognized parameters.
- Unrelated article sections.

### 11.6. Idempotency

Where an operation is intended to normalize content,
repeated application should generally produce a
stable result.

Example:

```csharp
string firstResult = ApplyFix(input);
string secondResult = ApplyFix(firstResult);

Assert.That(secondResult, Is.EqualTo(firstResult));
```

Idempotency should be tested where it represents an
intended property of the processing operation.

Not every application operation is inherently idempotent.

### 11.7. Wiki and Language Applicability

MediaWiki sites may use different processing conventions,
templates, policies, and language-specific formatting rules.

Tests should consider applicable variations involving:

- Wiki configuration.
- Namespace.
- Language.
- Template availability.
- Local formatting conventions.
- MediaWiki extension availability.
- Wikimedia-specific behavior.

English Wikipedia behavior should not automatically be
assumed to apply to every MediaWiki installation.

---

## 12. Feature-specific Regression Coverage

### 12.1. General Fixes

General Fixes tests should validate:

- Individual correction behavior.
- Enabled and disabled states.
- Wiki-specific applicability.
- Language-specific applicability.
- Preservation of unrelated content.
- Interaction with other corrections.
- Repeated processing behavior.
- Associated edit summary information where implemented.

Individual General Fixes should be independently
testable wherever practical.

### 12.2. Article Alerts

Article Alert tests should validate:

- Detection of applicable conditions.
- Absence of alerts for valid content.
- Enabled and disabled alert preferences.
- Alert identifiers.
- Alert counts.
- Source locations where available.
- Multiple occurrences.
- Protected content behavior.

Alert evaluation should not unintentionally modify
article content.

### 12.3. References

Reference tests should consider:

- Named references.
- Unnamed references.
- Self-closing references.
- Reference groups.
- Sub-references.
- Unknown attributes.
- Arbitrary attribute ordering.
- Duplicate reference names.
- Reference reuse.
- Malformed references.
- Incomplete references.
- Reference list structures.
- Protected content.
- Preservation of unrelated wikitext.

Reference regression tests are particularly important
because incorrect transformations may damage citation
structures or change article meaning.

### 12.4. Wikilinks and Redirects

Tests should consider:

- Piped links.
- Unpiped links.
- Section links.
- Relative links.
- Interwiki links.
- Leading colons.
- Nested markup.
- Duplicate links.
- Missing destinations.
- Redirect chains.
- Normalized titles.
- Converted titles.
- Protected regions.
- Invalid or unsupported link structures.

Analysis components should preserve the original source
text and accurately report relevant occurrences.

### 12.5. List Providers

List provider tests should consider:

- Valid input.
- Invalid input.
- Empty results.
- Duplicate results.
- Pagination.
- Continuation handling.
- Cancellation.
- API errors.
- Provider-specific configuration.
- Result ordering where applicable.

List provider tests should distinguish list generation
behavior from user interface presentation.

### 12.6. Custom Modules

Custom module tests should consider:

- Valid C# compilation.
- Invalid C# compilation.
- Valid Visual Basic compilation.
- Invalid Visual Basic compilation.
- Compilation diagnostics.
- Compilation references.
- Module usability.
- Enabled and disabled states.
- Article text modification.
- Edit summary contributions.
- Skip behavior.
- Runtime execution errors.
- Expression evaluation.

Additional compilation testing guidance is documented
in Roslyn.md.

### 12.7. MediaWiki API and CAPTCHA

API and CAPTCHA tests should consider:

- Request construction.
- Response interpretation.
- Authentication state.
- Error responses.
- Invalid or incomplete responses.
- Cancellation.
- Edit conflicts.
- Abuse Filter responses.
- CAPTCHA challenge identification.
- CAPTCHA response parameter construction.
- Preservation of pending edit information.
- Retry behavior.
- Successful continuation following verification.

CAPTCHA provider-specific tests should validate the
applicable supported request and response contracts.

Automated tests should not attempt to bypass or solve
live CAPTCHA challenges.

### 12.8. Profiles and Preferences

Configuration-related tests should consider:

- Default values.
- Configuration serialization.
- Configuration deserialization.
- Missing configuration values.
- Invalid configuration values.
- Persistence.
- Migration.
- Backward compatibility.
- Credential storage abstractions.
- Site-specific account information.
- Site-specific permission isolation.

Tests must not require real user authentication credentials.

The feature-specific sections describe intended testing
coverage and do not imply that every listed scenario
currently has an implemented test.

---

## 13. Asynchronous Testing

### 13.1. Asynchronous Test Methods

Asynchronous functionality should be tested using
appropriately asynchronous test methods.

Example:

```csharp
[Test]
public async Task OperationAsync_ValidInput_ReturnsResult()
{
    var result = await OperationAsync();

    Assert.That(result, Is.Not.Null);
}
```

Asynchronous test methods should generally return Task.

Async void test methods should be avoided.

### 13.2. Observing Tasks

Tasks returned by asynchronous operations must be
appropriately observed.

Tests should not ignore returned Task instances when
their completion or failure affects the expected result.

Unobserved tasks may cause:

- False successful test results.
- Unreported exceptions.
- Unpredictable test behavior.
- Interference with subsequent tests.

NUnit analyzer diagnostics relating to unobserved tasks
should be investigated and corrected.

### 13.3. Asynchronous Exception Testing

Asynchronous exceptions should be validated using
appropriate asynchronous assertion APIs.

Example:

```csharp
Assert.ThrowsAsync<InvalidOperationException>(
    async () => await OperationAsync());
```

The assertion should observe the asynchronous operation
and validate the intended exception behavior.

### 13.4. Cancellation Testing

Cancellation tests should validate behavior associated
with cooperative cancellation.

Relevant scenarios may include:

- Cancellation before an operation begins.
- Cancellation during an operation.
- Cancellation while waiting for an external response.
- Preservation of application consistency.
- Cleanup following cancellation.
- Prevention of unintended subsequent operations.

Cancellation tests should avoid unnecessary dependence
on unpredictable timing.

### 13.5. Timing Dependencies

Tests should avoid arbitrary delays where deterministic
synchronization mechanisms are available.

Unnecessary timing dependencies may produce tests that
pass locally but fail intermittently in automated
build environments.

---

## 14. Test Data and External Dependencies

### 14.1. Test Data

Test data should accurately represent the behavior
being validated.

Examples include:

- Wikitext fragments.
- Complete representative articles.
- API response samples.
- Configuration documents.
- Custom module source code.
- Regular expression patterns.
- Reference markup.
- Wikilink structures.

Test data should be sufficiently representative without
introducing unnecessary complexity.

### 14.2. External Test Files

Larger test inputs may be maintained in dedicated
test resource files.

External test files should:

- Use predictable paths.
- Be included in the applicable test configuration.
- Remain available in automated build environments.
- Avoid dependencies on developer-specific directories.
- Include applicable attribution information.
- Avoid containing sensitive information.

### 14.3. Test Doubles

Test doubles may be used to isolate components from
external dependencies.

Common test double concepts include:

| Type | Purpose |
|------|---------|
| Fake | Provides a simplified working implementation. |
| Stub | Provides predetermined responses. |
| Mock | Supports verification of expected interactions. |
| Spy | Records interactions for subsequent validation. |

The selected test double should reflect the actual
requirements of the test.

### 14.4. Network Communication

Automated unit tests should generally avoid live
network communication.

MediaWiki API behavior may be validated using:

- Representative API responses.
- Controlled HTTP handlers.
- Test doubles.
- Recorded and sanitized response data.
- Explicit integration test environments.

Tests requiring live services should be clearly
identified and should not unnecessarily interfere
with routine regression testing.

### 14.5. Sensitive Information

Test data must not contain:

- Real passwords.
- Authentication tokens.
- Session cookies.
- Private API credentials.
- Personal user information.
- Sensitive diagnostic information.

Synthetic or sanitized data should be used when
testing authentication and credential-related behavior.

### 14.6. File System Isolation

Tests involving file system operations should use
isolated temporary resources where practical.

Tests should avoid modifying:

- Actual Twain user preferences.
- Actual saved profiles.
- Production diagnostic files.
- Installed application files.
- Developer-specific configuration.

Temporary resources should be cleaned up after
test execution.

---

## 15. Test Lifecycle and Parallel Execution

### 15.1. Test Initialization

Test initialization should establish a predictable
starting state.

Initialization may include:

- Creating test objects.
- Preparing test data.
- Configuring test doubles.
- Creating temporary resources.
- Establishing required configuration.

Shared initialization should not obscure the conditions
being validated by individual tests.

### 15.2. Test Cleanup

Tests should release resources created during execution.

Cleanup may include:

- Disposing objects.
- Removing temporary files.
- Restoring modified configuration.
- Removing temporary credential entries.
- Unsubscribing from events.
- Cancelling background operations.

Cleanup should remain effective when a test fails.

### 15.3. Shared Application State

Historical application architecture may contain
shared or static state.

Tests modifying shared state should restore that state
where practical.

Shared state may include:

- Global configuration.
- Static caches.
- Wiki configuration.
- Processing preferences.
- Shared regular expressions.
- Application-level services.

Reducing unnecessary shared state improves both
application maintainability and test independence.

### 15.4. Parallel Execution

Parallel execution may reduce overall test duration
when tests are independent.

Parallel execution should not be enabled indiscriminately.

Potential conflicts include:

- Shared static state.
- Shared files.
- Shared credential entries.
- Shared application configuration.
- Shared network resources.
- User interface thread requirements.

Tests that cannot safely execute concurrently should
be appropriately isolated.

NonParallelizable may be used when justified by the
actual requirements of a test or fixture.

### 15.5. Deterministic Execution

Tests should produce consistent results when executed
under equivalent conditions.

Intermittent failures should be investigated rather
than routinely ignored or retried.

---

## 16. NUnit Analyzers

### 16.1. Overview

NUnit.Analyzers provides static analysis of NUnit
test code.

Analyzer diagnostics help identify potential
problems involving:

- Incorrect assertion usage.
- Invalid test method signatures.
- Invalid test case parameters.
- Unobserved asynchronous operations.
- Incorrect exception assertions.
- Unsupported testing patterns.
- Potentially ineffective assertions.

### 16.2. Analyzer Diagnostics

Analyzer diagnostics should be reviewed as part
of normal development.

An analyzer diagnostic may identify a test that:

- Does not validate its intended behavior.
- May not execute correctly.
- Uses an inappropriate assertion.
- Does not observe an asynchronous result.
- Contains invalid configuration.

Analyzer diagnostics should not be suppressed without
an understandable technical justification.

### 16.3. Analyzer Upgrades

Updating NUnit.Analyzers may introduce new diagnostics
even when application functionality has not changed.

New diagnostics should be evaluated individually.

Where appropriate:

- Correct the affected test.
- Update obsolete assertion syntax.
- Improve asynchronous test behavior.
- Clarify test configuration.
- Document justified exceptions.

Analyzer upgrades should be validated against the
complete test suite.

---

## 17. Running Automated Tests

### 17.1. Visual Studio Test Explorer

Visual Studio Test Explorer provides an integrated
environment for discovering and executing NUnit tests.

Typical operations include:

- Discovering available tests.
- Running all tests.
- Running selected tests.
- Debugging individual tests.
- Reviewing failed assertions.
- Reviewing test execution duration.
- Filtering tests by project or name.

During normal development, targeted tests may be
executed while implementing an individual change.

The complete test suite should be executed before
committing applicable changes.

### 17.2. .NET Command-line Interface

The complete test suite may be executed from the
solution directory using:

```bash
dotnet test
```

A specific test project may be executed using:

```bash
dotnet test Twain.Tests/Twain.Tests.csproj
```

A Release configuration may be tested using:

```bash
dotnet test -c Release
```

Tests may be executed without rebuilding when the
applicable assemblies have already been built:

```bash
dotnet test --no-build
```

The no-build option should not be used to validate
unbuilt source code changes.

### 17.3. Filtering Tests

Specific tests may be selected using supported
.NET test filtering expressions.

Example:

```bash
dotnet test --filter "FullyQualifiedName~Reference"
```

A specific test category may be selected using:

```bash
dotnet test --filter "TestCategory=Regression"
```

Category filtering requires the applicable category
to be defined in the test suite.

Filtered test execution is useful during development
but does not replace complete regression validation.

### 17.4. Test Result Files

Test results may be recorded using supported
test loggers.

Example:

```bash
dotnet test --logger "trx"
```

TRX files may be useful for:

- Automated build reporting.
- Regression investigation.
- Historical test result comparison.
- Release validation records.

Test result files should not unnecessarily contain
sensitive information.

### 17.5. Test Discovery Problems

If expected tests are not discovered, investigate:

- Test project configuration.
- NUnit package availability.
- Test adapter availability.
- Microsoft.NET.Test.Sdk availability.
- Test attributes.
- Build errors.
- Target framework compatibility.
- Test method signatures.
- Test execution environment.

A successful test run with unexpectedly missing
tests should not be considered sufficient validation.

---

## 18. Continuous Integration

### 18.1. Overview

Automated testing forms part of Twain's continuous
integration and release validation practices.

GitHub Actions may be used to execute automated
build and test workflows.

### 18.2. Build Validation

Automated workflows should validate applicable
operations including:

- NuGet package restoration.
- Solution compilation.
- Automated test discovery.
- Automated test execution.
- Compiler diagnostics.
- Test analyzer diagnostics.
- Test result reporting.

The authoritative workflow configuration is maintained
in the applicable GitHub Actions workflow files.

### 18.3. Test Failures

Automated test failures should be investigated
before affected changes are considered validated.

Potential causes include:

- Application regressions.
- Incorrect test expectations.
- Environment-specific behavior.
- Dependency changes.
- Configuration differences.
- Intermittent test behavior.
- Missing test resources.

Test failures should not be assumed to represent
application defects until the cause is understood.

### 18.4. Environment Compatibility

Automated test workflows should account for the
requirements of the selected execution environment.

Platform-specific tests may require:

- Operating system-specific runners.
- Conditional execution.
- Appropriate test categories.
- Explicit environment configuration.

Cross-platform test execution should be expanded
as Twain's platform support develops.

### 18.5. Release Validation

Automated testing supports release readiness but
does not independently establish that a release
is ready for distribution.

Release validation should also consider:

- Published application behavior.
- Installation.
- Application updates.
- User interface functionality.
- Wiki authentication.
- Representative editing workflows.
- Configuration compatibility.
- Platform-specific behavior.

Build and release procedures are documented
separately.

---

## 19. Development and Commit Standards

### 19.1. Incremental Development

Twain follows an incremental development approach.

Individual changes should remain reasonably focused
and independently verifiable.

Where practical, a development change should include:

1. Implementation of the intended behavior.
2. Relevant automated tests.
3. Successful solution compilation.
4. Successful targeted test execution.
5. Successful complete test execution.
6. Applicable manual validation.
7. A descriptive source control commit.

### 19.2. Defect Correction

When correcting a defect:

1. Identify the incorrect behavior.
2. Establish a reproducible example.
3. Add or update a regression test where practical.
4. Confirm that the test identifies the incorrect behavior.
5. Implement the correction.
6. Confirm that the regression test passes.
7. Execute related tests.
8. Execute the complete test suite.
9. Perform applicable manual validation.
10. Commit the correction and associated tests.

Where an automated regression test is impractical,
the applicable manual validation should be documented.

### 19.3. Refactoring

Refactoring should preserve intended externally
observable behavior.

Existing tests provide an important baseline
during architectural changes.

Tests should not be modified merely to accommodate
unintended behavioral changes introduced during
refactoring.

Changes to test expectations should be supported
by an intentional change in requirements or
documented behavior.

### 19.4. Commit Readiness

The normal development standard is that applicable
changes should build successfully and pass the
complete automated test suite before being committed.

Documentation-only changes may not require complete
application regression testing when no executable
code or build configuration has changed.

Exceptions should be deliberate and documented
where appropriate.

### 19.5. Failed Tests

A failed test should be treated as an investigation
requirement.

A test should not be:

- Deleted solely because it fails.
- Ignored without justification.
- Modified to accept incorrect behavior.
- Repeatedly executed until it passes without
  investigating intermittent behavior.

Test expectations should reflect intended application
requirements.

---

## 20. Regression Test Traceability

### 20.1. Overview

Regression tests should retain sufficient context
to explain the behavior they protect.

Relevant sources may include:

- Twain GitHub issues.
- Historical AutoWikiBrowser Phabricator tasks.
- User-reported defects.
- Development investigations.
- Historical compatibility requirements.
- MediaWiki behavior changes.

### 20.2. Historical AutoWikiBrowser Issues

Applicable historical AutoWikiBrowser defects may
be investigated and corrected within Twain.

Where a regression test relates to a historical
Phabricator task, the original task identifier
should be retained where practical.

Example:

```csharp
// Regression coverage for MediaWiki Phabricator T123456.
```

The identifier in this example is illustrative.

Historical issue references should not imply that
Twain controls or maintains the original
AutoWikiBrowser issue tracker.

### 20.3. Twain Issues

Tests associated with Twain-specific defects may
reference the applicable GitHub issue.

Issue references may be maintained through:

- Test comments.
- Test descriptions.
- Commit messages.
- Pull requests.
- Release documentation.

References should provide useful context without
unnecessarily complicating test names.

### 20.4. Behavioral Requirements

Tests may also document important behavioral
requirements that are not associated with a
reported defect.

Examples include:

- Preserving unknown reference attributes.
- Preventing modifications inside protected regions.
- Respecting disabled General Fixes.
- Preserving pending edits during CAPTCHA verification.
- Isolating wiki-specific account permissions.
- Preserving unrelated article content.

Such tests help establish and preserve the intended
behavior of modernized components.

---

## 21. Code Coverage

### 21.1. Overview

Code coverage measures which portions of application
code are exercised during automated testing.

Coverage may provide useful information about
areas requiring additional testing.

### 21.2. Coverage Measurements

Common coverage measurements include:

| Measurement | Description |
|-------------|-------------|
| Line Coverage | The proportion of executable source lines exercised. |
| Branch Coverage | The proportion of conditional execution paths exercised. |
| Method Coverage | The proportion of methods exercised. |

Coverage measurements should be interpreted in
the context of the associated functionality.

### 21.3. Coverage Limitations

High code coverage does not independently guarantee:

- Correct application behavior.
- Effective assertions.
- Complete regression coverage.
- Correct handling of boundary conditions.
- Security.
- Performance.
- Compatibility.

A test may execute code without adequately validating
its behavior.

### 21.4. Coverage Priorities

Additional coverage should prioritize areas where
incorrect behavior could have significant consequences.

Examples include:

- Wikitext modification.
- Reference processing.
- General Fixes.
- Authentication.
- Credential management.
- Administrative operations.
- API error handling.
- Configuration persistence.
- Custom module execution.
- Cancellation.

### 21.5. Coverage Infrastructure

Additional code coverage tooling may be evaluated
as part of continued testing infrastructure
modernization.

Potential approaches include:

- Visual Studio code coverage tools.
- Coverlet.
- .NET coverage collection tools.
- GitHub Actions coverage reporting.

The inclusion of a tool in this section does not
indicate that it is currently installed or configured.

Coverage targets should be established separately
when sufficient baseline measurements are available.

---

## 22. Performance and Resource Management

### 22.1. Test Execution Performance

The automated test suite should remain practical
for frequent development use.

Test execution performance may be affected by:

- Large test datasets.
- Repeated initialization.
- Dynamic compilation.
- File system operations.
- Network dependencies.
- Shared state restrictions.
- Excessive synchronization.
- Unnecessary delays.

Slow tests should be investigated when they
materially affect development productivity.

### 22.2. Test Execution Duration

Potential measurements include:

- Complete test suite duration.
- Individual fixture duration.
- Individual test duration.
- Test discovery duration.
- Initialization duration.
- Cleanup duration.

Measurements should be collected under reasonably
comparable conditions.

### 22.3. Performance Tests

Performance tests serve a different purpose from
normal functional regression tests.

Performance measurements may be affected by:

- Hardware.
- Operating system.
- Runtime configuration.
- Background processes.
- Build configuration.
- Available memory.
- Execution environment.

Strict timing assertions should not be introduced
without accounting for environmental variability.

### 22.4. Resource Cleanup

Tests should appropriately release:

- Streams.
- Temporary files.
- HTTP resources.
- Cancellation token sources.
- Event subscriptions.
- Background tasks.
- Temporary configuration.
- Other disposable resources.

Dynamic assembly loading may introduce additional
resource lifetime considerations.

### 22.5. Performance Investigation

Application performance investigation and optimization
are managed through the dedicated Twain performance
workstream.

Test infrastructure improvements should support that
workstream without replacing specialized profiling
or benchmarking tools.

---

## 23. Build and Distribution

### 23.1. Build Integration

NUnit dependencies are restored through the normal
NuGet package restoration process.

The automated test project should build successfully
through:

- Visual Studio.
- The .NET command-line interface.
- GitHub Actions.
- Supported Twain build configurations.

### 23.2. Test Dependency Isolation

Testing dependencies should generally remain isolated
from production application projects.

NUnit, test adapters, and test analyzers should not
be unnecessarily included in the distributed
Twain application.

### 23.3. Published Application Validation

Automated tests generally validate compiled application
components within a test execution environment.

Published application behavior may differ due to:

- Self-contained deployment.
- Single-file deployment.
- Assembly resolution.
- Native dependencies.
- Embedded resources.
- Application configuration.
- Installation paths.
- Operating system integration.

Published application validation remains necessary
even when the complete automated test suite passes.

### 23.4. Distribution Size

Test assemblies and testing infrastructure should
not contribute unnecessarily to the published
application distribution size.

Published application size optimization is managed
through a separate development workstream.

---

## 24. Upgrade Procedure

NUnit and associated testing dependencies should
be upgraded incrementally and independently of
unrelated architectural changes where practical.

### 24.1. Pre-upgrade Review

Before upgrading:

1. Identify the currently installed NUnit version.
2. Identify the installed test adapter version.
3. Identify the installed NUnit.Analyzers version.
4. Identify the installed Microsoft.NET.Test.Sdk version.
5. Review upstream release notes.
6. Review breaking changes.
7. Review assertion API changes.
8. Review test discovery changes.
9. Review asynchronous testing changes.
10. Review analyzer changes.
11. Review target framework compatibility.
12. Review licensing requirements.
13. Establish a known working test baseline.

The baseline should include the number of discovered,
executed, passed, failed, and skipped tests.

### 24.2. Dependency Update

1. Update the applicable NuGet package references.
2. Ensure testing dependencies remain compatible.
3. Restore NuGet packages.
4. Review dependency changes.
5. Rebuild the Twain solution.
6. Resolve compilation errors.
7. Review compiler warnings.
8. Review NUnit analyzer diagnostics.
9. Execute the complete automated test suite.

### 24.3. Functional Validation

After updating testing dependencies:

1. Verify test discovery.
2. Compare discovered test counts against the baseline.
3. Verify execution of standard tests.
4. Verify parameterized test execution.
5. Verify asynchronous test execution.
6. Verify exception assertions.
7. Verify fixture initialization and cleanup.
8. Verify applicable platform-specific tests.
9. Verify Visual Studio Test Explorer integration.
10. Verify command-line test execution.
11. Verify applicable GitHub Actions workflows.
12. Review unexpected skipped or ignored tests.

A reduction in discovered test count should be
investigated before accepting the upgrade.

### 24.4. Completion

After successful validation:

- Update relevant documentation.
- Update applicable dependency records.
- Record significant testing infrastructure changes.
- Commit dependency changes separately where practical.
- Retain the ability to revert the upgrade if
  regressions are identified.

---

## 25. Validation Checklists

### 25.1. Individual Development Change

- [ ] The intended behavior is clearly defined.
- [ ] Relevant existing tests have been reviewed.
- [ ] New tests have been added where appropriate.
- [ ] Positive behavior is validated.
- [ ] Negative behavior is validated.
- [ ] Relevant boundary conditions are validated.
- [ ] Unrelated content is preserved where applicable.
- [ ] The solution builds successfully.
- [ ] Targeted tests pass.
- [ ] The complete test suite passes.
- [ ] Applicable manual validation is complete.
- [ ] The change is ready for an individual commit.

### 25.2. Testing Infrastructure Change

- [ ] Testing dependencies restore successfully.
- [ ] The test project builds successfully.
- [ ] Expected tests are discovered.
- [ ] Standard tests execute correctly.
- [ ] Parameterized tests execute correctly.
- [ ] Asynchronous tests execute correctly.
- [ ] Fixture initialization operates correctly.
- [ ] Fixture cleanup operates correctly.
- [ ] Analyzer diagnostics have been reviewed.
- [ ] Unexpected test count changes have been investigated.
- [ ] Unexpected skipped tests have been investigated.
- [ ] Visual Studio test execution operates correctly.
- [ ] Command-line test execution operates correctly.
- [ ] Applicable automated workflows operate correctly.

### 25.3. Release Validation

- [ ] The intended release configuration builds successfully.
- [ ] The complete automated test suite passes.
- [ ] Unexpected skipped or ignored tests have been reviewed.
- [ ] Applicable regression tests pass.
- [ ] Automated build workflows complete successfully.
- [ ] The published application starts successfully.
- [ ] Representative editing workflows operate correctly.
- [ ] Application installation operates correctly.
- [ ] Application updating operates correctly.
- [ ] Applicable manual validation is complete.
- [ ] Known release limitations are documented.

---

## 26. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Tests are not discovered. | Missing or incompatible test adapter or SDK. | Review test project dependencies and configuration. |
| Test project fails to build. | Compilation error or incompatible dependency. | Review compiler diagnostics and package compatibility. |
| NUnit analyzer reports an error. | Invalid or ineffective testing pattern. | Review the diagnostic and correct the associated test. |
| Asynchronous test passes unexpectedly. | Returned Task is not observed. | Review asynchronous test execution and assertions. |
| Test fails only when the complete suite runs. | Shared state or test ordering dependency. | Review fixture isolation and cleanup. |
| Test fails intermittently. | Timing, concurrency, or external dependency. | Investigate deterministic execution and synchronization. |
| Test fails only in GitHub Actions. | Environment or configuration difference. | Review runner configuration, resources, and platform requirements. |
| Test fails only on a particular operating system. | Platform-specific behavior. | Review platform requirements and applicable test restrictions. |
| Expected text differs from actual text. | Processing regression or incorrect expectation. | Review the complete output, including whitespace and markup. |
| Test execution becomes unusually slow. | Expensive setup, compilation, or external dependency. | Review test durations and resource usage. |
| Test count decreases unexpectedly. | Discovery or configuration problem. | Compare discovered tests against the previous baseline. |
| Tests pass but the published application fails. | Deployment-specific behavior. | Review publish configuration and installed application dependencies. |
| Credential-related test fails. | Platform requirement or unavailable credential storage. | Review test isolation and credential store configuration. |
| Test leaves temporary resources behind. | Incomplete cleanup. | Review disposal and teardown behavior. |

Troubleshooting should distinguish testing infrastructure
problems from application behavior and environmental
requirements.

---

## 27. Known Limitations

Current testing considerations include:

- Automated tests do not replace manual application validation.
- Successful test execution does not guarantee correct
  behavior in every MediaWiki environment.
- Graphical user interface testing may require additional
  infrastructure.
- Platform-specific tests may require particular operating
  systems or services.
- Historical shared application state may limit safe
  parallel execution.
- Live API behavior may differ from representative
  test responses.
- Published application behavior may differ from
  development test execution.
- Existing regression coverage may not include every
  historical AutoWikiBrowser defect.
- Code coverage does not independently establish
  test quality.
- Some application behaviors require manual or
  environment-specific validation.

These considerations should be reviewed as Twain's
testing infrastructure evolves.

---

## 28. Future Improvements

The following improvements may be considered during
future development cycles.

| ID | Improvement |
|----|-------------|
| NUN-01 | Continue modernization of historical NUnit tests. |
| NUN-02 | Improve test organization according to application architecture. |
| NUN-03 | Expand regression coverage for historical AutoWikiBrowser defects. |
| NUN-04 | Expand General Fixes positive and negative testing. |
| NUN-05 | Expand reference parsing and preservation tests. |
| NUN-06 | Expand wikilink and redirect analysis tests. |
| NUN-07 | Expand MediaWiki API response and error handling tests. |
| NUN-08 | Expand CAPTCHA provider-specific regression coverage. |
| NUN-09 | Expand asynchronous operation and cancellation testing. |
| NUN-10 | Expand configuration persistence and migration tests. |
| NUN-11 | Improve test isolation from shared application state. |
| NUN-12 | Evaluate safe parallel test execution. |
| NUN-13 | Evaluate automated code coverage collection. |
| NUN-14 | Evaluate historical test result reporting. |
| NUN-15 | Improve test execution duration measurements. |
| NUN-16 | Expand custom module compilation and execution tests. |
| NUN-17 | Expand ViewModel and presentation state testing. |
| NUN-18 | Evaluate Avalonia headless testing infrastructure. |
| NUN-19 | Evaluate automated graphical user interface regression testing. |
| NUN-20 | Expand cross-platform test execution. |
| NUN-21 | Evaluate property-based testing for wikitext processing. |
| NUN-22 | Evaluate fuzz testing for applicable parsers and scanners. |
| NUN-23 | Improve regression test traceability to reported defects. |
| NUN-24 | Improve automated release validation reporting. |
| NUN-25 | Establish documented test coverage baselines. |

These identifiers are local documentation references
and do not replace the project's formal development
task register.

Implementation is subject to development priorities,
architectural review, and compatibility requirements.

Feature-specific regression tests should generally
be implemented within their associated development
workstreams.

The following related areas remain separate
development workstreams:

- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Registry and legacy profile migration.
- Remaining AWB compatibility identifiers.
- Published application size optimization.
- Performance investigation.
- Reference modernization.
- Wikilink modernization.
- General Fixes modernization.
- CAPTCHA modernization.
- Historical AutoWikiBrowser defect investigation.

---

## 29. Related Documentation

Related Twain documentation includes:

- Project Terminology.
- Solution Architecture.
- Development Environment.
- Dependency Audit.
- Code Health Assessment.
- Developer and Contributor Guide.
- Build, Packaging, and Release Procedures.
- Custom Module Development Guide.
- Troubleshooting and Diagnostics Guide.
- Documentation Standards and Templates.

Related development documentation:

- [Monaco Editor](Monaco.md)
- [Roslyn](Roslyn.md)
- [Avalonia](Avalonia.md)

External documentation:

- [NUnit Website](https://nunit.org/)
- [NUnit Documentation](https://docs.nunit.org/)
- [NUnit GitHub Repository](https://github.com/nunit/nunit)
- [NUnit Releases](https://github.com/nunit/nunit/releases)
- [NUnit NuGet Package](https://www.nuget.org/packages/NUnit)
- [NUnit Test Adapter](https://www.nuget.org/packages/NUnit3TestAdapter)
- [NUnit Analyzers](https://www.nuget.org/packages/NUnit.Analyzers)
- [Microsoft.NET.Test.Sdk](https://www.nuget.org/packages/Microsoft.NET.Test.Sdk)
- [.NET Unit Testing Documentation](https://learn.microsoft.com/dotnet/core/testing/)
- [.NET Test Command](https://learn.microsoft.com/dotnet/core/tools/dotnet-test)

---

## 30. Document Maintenance

This document should be reviewed whenever changes
materially affect Twain's automated testing
infrastructure or development validation practices.

Relevant changes include:

- NUnit dependency upgrades.
- Test adapter upgrades.
- NUnit analyzer upgrades.
- .NET target framework changes.
- Test project architecture changes.
- Test organization changes.
- Assertion convention changes.
- Test execution configuration changes.
- Automated workflow changes.
- Code coverage infrastructure changes.
- User interface testing changes.
- Platform support changes.
- Regression testing requirements.
- Release validation procedure changes.

The document should distinguish implemented
functionality from proposed or planned improvements.

Historical testing information should be retained
where it provides useful migration, compatibility,
or regression context.

### 30.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial NUnit development documentation following migration to NUnit 4 and continued expansion of Twain's automated regression testing infrastructure. |
