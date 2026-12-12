using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using NUnit.Framework;
using Twain.Core.API;
using Twain.Core.API.Capabilities;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.API.Capabilities;

[TestFixture]
public class ApiCapabilitiesResolverTests
{
    private const string WikiUrl =
        "https://example.invalid/w/";

    private const string CompleteResponse = """
        {
            "paraminfo": {
                "modules": [
                    {
                        "name": "main",
                        "path": "main",
                        "parameters": [
                            { "name": "assert" },
                            { "name": "assertuser" }
                        ]
                    },
                    {
                        "name": "edit",
                        "path": "edit",
                        "parameters": [
                            { "name": "title" },
                            { "name": "text" },
                            { "name": "token" },
                            { "name": "baserevid" },
                            { "name": "basetimestamp" },
                            { "name": "starttimestamp" },
                            { "name": "createonly" },
                            { "name": "nocreate" },
                            { "name": "captchaid" },
                            { "name": "captchaword" }
                        ]
                    }
                ]
            }
        }
        """;

    private const string PartialResponse = """
        {
            "paraminfo": {
                "modules": [
                    {
                        "name": "main",
                        "path": "main",
                        "parameters": [
                            { "name": "assert" },
                            { "name": "assertuser" }
                        ]
                    }
                ]
            }
        }
        """;

    private static AsyncApiEditModern CreateEditor(
        FakeApiEditModernOperations operations)
    {
        return new AsyncApiEditModern(
            new ApiEdit(WikiUrl),
            null!,
            operations);
    }

    #region Successful capability discovery

    [Test]
    public async Task ResolveEditCapabilitiesAsync_ReturnsBothModules()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.True);
            Assert.That(snapshot.Modules.Count, Is.EqualTo(2));
            Assert.That(snapshot.ApiUrl, Is.EqualTo(editor.ApiURL));
            Assert.That(snapshot.Modules.ContainsKey("main"), Is.True);
            Assert.That(snapshot.Modules.ContainsKey("edit"), Is.True);
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
        });
    }

    [TestCase("main", "assert")]
    [TestCase("main", "assertuser")]
    [TestCase("edit", "baserevid")]
    [TestCase("edit", "basetimestamp")]
    [TestCase("edit", "starttimestamp")]
    [TestCase("edit", "createonly")]
    [TestCase("edit", "nocreate")]
    [TestCase("edit", "captchaid")]
    [TestCase("edit", "captchaword")]
    public async Task ResolveEditCapabilitiesAsync_PreservesParameters(
        string moduleName,
        string parameterName)
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.That(
            snapshot.Modules[moduleName]
                .SupportsParameter(parameterName),
            Is.True);
    }

    [Test]
    public async Task ResolveAsync_ReturnsOnlyRequestedModules()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(new[] { "edit" });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules.ContainsKey("edit"), Is.True);
            Assert.That(snapshot.Modules.ContainsKey("main"), Is.False);
        });
    }

    [Test]
    public async Task ResolveAsync_WithNoModules_DoesNotSendRequest()
    {
        FakeApiEditModernOperations operations = new();

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(Array.Empty<string>());

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.False);
            Assert.That(snapshot.Modules, Is.Empty);
            Assert.That(snapshot.ApiUrl, Is.EqualTo(editor.ApiURL));
            Assert.That(operations.HttpGetCallCount, Is.Zero);
        });
    }

    #endregion

    #region Request construction

    [Test]
    public async Task ResolveEditCapabilitiesAsync_UsesParamInfoAction()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        await resolver.ResolveEditCapabilitiesAsync();

        Uri request = new(operations.HttpGetUrl);

        Assert.Multiple(() =>
        {
            Assert.That(
                request.Query,
                Does.Contain("action=paraminfo"));

            Assert.That(
                request.Query,
                Does.Not.Contain("action=query"));

            Assert.That(
                request.Query,
                Does.Contain("format=json"));

            Assert.That(
                Uri.UnescapeDataString(request.Query),
                Does.Contain("modules=main|edit"));
        });
    }

    [Test]
    public async Task ResolveAsync_UsesCurrentApiEndpoint()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        await resolver.ResolveEditCapabilitiesAsync();

        Uri request = new(operations.HttpGetUrl);

        Assert.Multiple(() =>
        {
            Assert.That(
                request.GetLeftPart(UriPartial.Path),
                Is.EqualTo(editor.ApiURL));

            Assert.That(
                operations.HttpGetEditor,
                Is.SameAs(editor.SynchronousEditor));

            Assert.That(
                operations.HttpGetCancellationToken.CanBeCanceled,
                Is.True);
        });
    }

    [Test]
    public async Task ResolveAsync_RemovesDuplicateModuleNames()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[] { "main", "edit", "main", "edit" });

        Uri request = new(operations.HttpGetUrl);

        Assert.Multiple(() =>
        {
            Assert.That(
                Uri.UnescapeDataString(request.Query),
                Is.EqualTo(
                    "?action=paraminfo&format=json&modules=main|edit"));

            Assert.That(snapshot.Modules.Count, Is.EqualTo(2));
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ResolveAsync_EncodesSubmodulePaths()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        await resolver.ResolveAsync(
            new[] { "query+revisions", "query+siteinfo" });

        Uri request = new(operations.HttpGetUrl);

        Assert.Multiple(() =>
        {
            Assert.That(
                request.Query,
                Does.Contain("query%2Brevisions"));

            Assert.That(
                request.Query,
                Does.Contain("query%2Bsiteinfo"));

            Assert.That(
                Uri.UnescapeDataString(request.Query),
                Does.Contain(
                    "modules=query+revisions|query+siteinfo"));
        });
    }

    #endregion

    #region Partial and invalid responses

    [Test]
    public async Task ResolveAsync_WithPartialResponse_RetainsValidModule()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = PartialResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.True);
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules.ContainsKey("main"), Is.True);
            Assert.That(snapshot.Modules.ContainsKey("edit"), Is.False);
        });
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("not JSON")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("{\"paraminfo\":{\"modules\":[]}}")]
    [TestCase("{\"error\":{\"code\":\"unknown_action\"}}")]
    public async Task ResolveAsync_WithInvalidResponse_ReturnsEmptySnapshot(
        string? response)
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = response!
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.False);
            Assert.That(snapshot.Modules, Is.Empty);
            Assert.That(snapshot.ApiUrl, Is.EqualTo(editor.ApiURL));
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
        });
    }

    [Test]
    public async Task ResolveAsync_WithUnknownModule_ReturnsEmptySnapshot()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveAsync(
                new[] { "unknown-module" });

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.HasCapabilities, Is.False);
            Assert.That(snapshot.Modules, Is.Empty);
        });
    }

    [Test]
    public async Task ResolveAsync_WithMalformedModule_RetainsValidModule()
    {
        const string response = """
            {
                "paraminfo": {
                    "modules": [
                        {
                            "path": "main",
                            "parameters": [
                                { "name": "assert" }
                            ]
                        },
                        {
                            "path": "edit",
                            "parameters": [
                                { "name": null }
                            ]
                        }
                    ]
                }
            }
            """;

        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = response
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules.Count, Is.EqualTo(1));
            Assert.That(snapshot.Modules.ContainsKey("main"), Is.True);
            Assert.That(snapshot.Modules.ContainsKey("edit"), Is.False);
        });
    }

    #endregion

    #region Cancellation and transport failures

    [Test]
    public async Task ResolveAsync_WhenAlreadyCancelled_DoesNotSendRequest()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        using CancellationTokenSource cancellation = new();

        cancellation.Cancel();

        await Assert.CatchAsync<OperationCanceledException>(
            async () =>
                await resolver.ResolveEditCapabilitiesAsync(
                    cancellation.Token));

        Assert.That(operations.HttpGetCallCount, Is.Zero);
    }

    [Test]
    public async Task ResolveAsync_WhenCancelledDuringRequest_PropagatesCancellation()
    {
        using CancellationTokenSource cancellation = new();

        FakeApiEditModernOperations operations = new()
        {
            HttpGetHandler = (_, _, token) =>
            {
                cancellation.Cancel();

                token.ThrowIfCancellationRequested();

                return CompleteResponse;
            }
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        await Assert.CatchAsync<OperationCanceledException>(
            async () =>
                await resolver.ResolveEditCapabilitiesAsync(
                    cancellation.Token));

        Assert.Multiple(() =>
        {
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
            Assert.That(editor.IsActive, Is.False);
            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Aborted));
        });
    }

    [Test]
    public async Task ResolveAsync_WhenCancelledAfterResponse_PropagatesCancellation()
    {
        using CancellationTokenSource cancellation = new();

        FakeApiEditModernOperations operations = new()
        {
            HttpGetHandler = (_, _, _) =>
            {
                cancellation.Cancel();

                return CompleteResponse;
            }
        };

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        await Assert.CatchAsync<OperationCanceledException>(
            async () =>
                await resolver.ResolveEditCapabilitiesAsync(
                    cancellation.Token));

        Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
    }

    [Test]
    public async Task ResolveAsync_WhenTransportFails_PreservesException()
    {
        HttpRequestException expectedException = new(
            "Simulated capability retrieval failure.");

        FakeApiEditModernOperations operations = new()
        {
            HttpGetHandler = (_, _, _) =>
                throw expectedException
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        HttpRequestException? actualException =
            await Assert.ThrowsAsync<HttpRequestException>(
                async () =>
                    await resolver.ResolveEditCapabilitiesAsync());

        Assert.Multiple(() =>
        {
            Assert.That(actualException, Is.SameAs(expectedException));
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(1));
            Assert.That(editor.IsActive, Is.False);
            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Failed));
        });
    }

    [Test]
    public async Task ResolveAsync_AfterTransportFailure_AllowsAnotherRequest()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetHandler = (_, _, _) =>
                throw new HttpRequestException(
                    "Simulated failure.")
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiCapabilitiesResolver resolver = new(editor);

        await Assert.ThrowsAsync<HttpRequestException>(
            async () =>
                await resolver.ResolveEditCapabilitiesAsync());

        operations.HttpGetHandler = null;
        operations.HttpGetResult = CompleteResponse;

        ApiCapabilitiesSnapshot snapshot =
            await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(snapshot.Modules.Count, Is.EqualTo(2));
            Assert.That(operations.HttpGetCallCount, Is.EqualTo(2));
            Assert.That(editor.IsActive, Is.False);
            Assert.That(
                editor.State,
                Is.EqualTo(AsyncApiEditModern.EditState.Ready));
        });
    }

    #endregion

    #region Editing context preservation

    [Test]
    public async Task ResolveAsync_PreservesExistingEditor()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        ApiEdit originalEditor = editor.SynchronousEditor;

        ApiCapabilitiesResolver resolver = new(editor);

        await resolver.ResolveEditCapabilitiesAsync();

        Assert.That(
            editor.SynchronousEditor,
            Is.SameAs(originalEditor));
    }

    [Test]
    public async Task ResolveAsync_PreservesOpenedPage()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        XmlDocument document = new();

        document.LoadXml("""
            <api curtimestamp="2026-12-10T12:00:00Z">
                <query>
                    <tokens csrftoken="test-token" />
                    <pages>
                        <page pageid="123"
                              ns="0"
                              title="Sandbox"
                              lastrevid="456">
                            <protection />
                            <revisions>
                                <rev revid="456"
                                     timestamp="2026-12-10T11:00:00Z">
                                    Original article text.
                                </rev>
                            </revisions>
                        </page>
                    </pages>
                </query>
            </api>
            """);

        editor.SynchronousEditor.InitializeOpenedPage(document);

        PageInfo originalPage = editor.Page;

        ApiCapabilitiesResolver resolver = new(editor);

        await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(editor.Page, Is.SameAs(originalPage));
            Assert.That(editor.Action, Is.EqualTo("edit"));
            Assert.That(editor.Page.Title, Is.EqualTo("Sandbox"));
            Assert.That(editor.Page.PageID, Is.EqualTo(123));
            Assert.That(editor.Page.RevisionID, Is.EqualTo(456));
            Assert.That(
                editor.Page.EditToken,
                Is.EqualTo("test-token"));
            Assert.That(
                editor.Page.Timestamp,
                Is.EqualTo("2026-12-10T11:00:00Z"));
            Assert.That(
                editor.Page.TokenTimestamp,
                Is.EqualTo("2026-12-10T12:00:00Z"));
        });
    }

    [Test]
    public async Task ResolveAsync_PreservesAuthenticationContext()
    {
        FakeApiEditModernOperations operations = new()
        {
            HttpGetResult = CompleteResponse
        };

        AsyncApiEditModern editor = CreateEditor(operations);

        XmlDocument document = new();

        document.LoadXml("""
            <api>
                <query>
                    <userinfo id="123" name="TestUser">
                        <groups>
                            <g>user</g>
                        </groups>
                        <rights>
                            <r>edit</r>
                        </rights>
                    </userinfo>
                </query>
            </api>
            """);

        UserInfo user = new(document);

        editor.SynchronousEditor.ApplyRefreshedUserInfo(
            editor.User,
            user);

        Guid originalSessionId =
            editor.SynchronousEditor.AuthenticationSessionId;

        ApiCapabilitiesResolver resolver = new(editor);

        await resolver.ResolveEditCapabilitiesAsync();

        Assert.Multiple(() =>
        {
            Assert.That(editor.User, Is.SameAs(user));
            Assert.That(editor.User.IsLoggedIn, Is.True);
            Assert.That(editor.User.Id, Is.EqualTo(123));
            Assert.That(editor.User.Name, Is.EqualTo("TestUser"));

            Assert.That(
                editor.SynchronousEditor.AuthenticationSessionId,
                Is.EqualTo(originalSessionId));
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void Constructor_WithNullEditor_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => new ApiCapabilitiesResolver(null!));
    }

    [Test]
    public async Task ResolveAsync_WithNullModules_Throws()
    {
        FakeApiEditModernOperations operations = new();

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        await Assert.ThrowsAsync<ArgumentNullException>(
            async () =>
                await resolver.ResolveAsync(null!));

        Assert.That(operations.HttpGetCallCount, Is.Zero);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("main|edit")]
    [TestCase("|")]
    public async Task ResolveAsync_WithInvalidModuleName_Throws(
        string? moduleName)
    {
        FakeApiEditModernOperations operations = new();

        ApiCapabilitiesResolver resolver =
            new(CreateEditor(operations));

        await Assert.ThrowsAsync<ArgumentException>(
            async () =>
                await resolver.ResolveAsync(
                    new[] { moduleName! }));

        Assert.That(operations.HttpGetCallCount, Is.Zero);
    }

    #endregion
}