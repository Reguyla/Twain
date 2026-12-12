using System;
using System.Text.Json;
using NUnit.Framework;
using Twain.Core.API.Capabilities;

namespace Twain.Tests.API.Capabilities;

[TestFixture]
public sealed class ApiModuleCapabilitiesParserTests
{
    #region Test helpers

    private const string ValidResponse = """
        {
            "paraminfo": {
                "modules": [
                    {
                        "name": "main",
                        "path": "main",
                        "prefix": "",
                        "parameters": [
                            { "name": "assert" },
                            { "name": "assertuser" }
                        ]
                    },
                    {
                        "name": "edit",
                        "path": "edit",
                        "prefix": "",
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

    private static string CreateResponse(
        string modulesJson)
    {
        return $$"""
            {
                "paraminfo": {
                    "modules": {{modulesJson}}
                }
            }
            """;
    }

    #endregion

    #region Valid capability responses

    [Test]
    public void TryParse_MainModule_ReturnsCapabilities()
    {
        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "main",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities!.ModuleName,
                Is.EqualTo("main"));

            Assert.That(
                capabilities.Parameters,
                Is.EquivalentTo(
                    new[] { "assert", "assertuser" }));
        });
    }

    [Test]
    public void TryParse_EditModule_ReturnsCapabilities()
    {
        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities!.ModuleName,
                Is.EqualTo("edit"));

            Assert.That(
                capabilities.Parameters,
                Has.Count.EqualTo(10));

            Assert.That(
                capabilities.SupportsParameter("baserevid"),
                Is.True);

            Assert.That(
                capabilities.SupportsParameter("assertuser"),
                Is.False);
        });
    }

    [TestCase("baserevid")]
    [TestCase("basetimestamp")]
    [TestCase("starttimestamp")]
    [TestCase("createonly")]
    [TestCase("nocreate")]
    [TestCase("captchaid")]
    [TestCase("captchaword")]
    public void TryParse_EditModule_PreservesAdvertisedParameter(
        string parameterName)
    {
        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.That(
            capabilities!.SupportsParameter(parameterName),
            Is.True);
    }

    [Test]
    public void TryParse_EmptyParameterArray_ReturnsEmptySnapshot()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "edit",
                    "path": "edit",
                    "parameters": []
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        Assert.That(
            capabilities!.Parameters,
            Is.Empty);
    }

    [Test]
    public void TryParse_DuplicateParameters_RemovesDuplicates()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "edit",
                    "parameters": [
                        { "name": "title" },
                        { "name": "text" },
                        { "name": "title" }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.That(
            capabilities!.Parameters,
            Is.EquivalentTo(
                new[] { "title", "text" }));
    }

    [Test]
    public void TryParse_AdditionalMetadata_IgnoresUnrecognizedFields()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "edit",
                    "path": "edit",
                    "prefix": "",
                    "mustbeposted": true,
                    "parameters": [
                        {
                            "name": "baserevid",
                            "type": "integer",
                            "required": false,
                            "description": "Base revision ID"
                        }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.That(
            capabilities!.SupportsParameter("baserevid"),
            Is.True);
    }

    #endregion

    #region Module identity and paths

    [Test]
    public void TryParse_ModuleWithoutPath_UsesModuleName()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "edit",
                    "parameters": [
                        { "name": "title" }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.That(
            capabilities!.ModuleName,
            Is.EqualTo("edit"));
    }

    [Test]
    public void TryParse_Submodule_UsesFullModulePath()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "revisions",
                    "path": "query+revisions",
                    "prefix": "rv",
                    "parameters": [
                        { "name": "prop" },
                        { "name": "limit" }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "query+revisions",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(
                capabilities!.ModuleName,
                Is.EqualTo("query+revisions"));

            Assert.That(
                capabilities.Parameters,
                Is.EquivalentTo(
                    new[] { "prop", "limit" }));
        });
    }

    [Test]
    public void TryParse_WhenPathExists_DoesNotMatchShortName()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "revisions",
                    "path": "query+revisions",
                    "parameters": []
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "revisions",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [TestCase("EDIT")]
    [TestCase("Edit")]
    [TestCase("unknown")]
    [TestCase("query+revisions")]
    public void TryParse_RequestedModuleNotFound_ReturnsFalse(
        string moduleName)
    {
        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                moduleName,
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryParse_DuplicateRequestedModules_ReturnsFalse()
    {
        string response = CreateResponse("""
            [
                {
                    "name": "edit",
                    "parameters": [
                        { "name": "title" }
                    ]
                },
                {
                    "name": "edit",
                    "parameters": [
                        { "name": "baserevid" }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryParse_MalformedUnrelatedModule_DoesNotPreventValidModule()
    {
        string response = CreateResponse("""
            [
                null,
                123,
                {
                    "name": "unrelated",
                    "parameters": null
                },
                {
                    "name": "edit",
                    "parameters": [
                        { "name": "title" }
                    ]
                }
            ]
            """);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(success, Is.True);

        Assert.That(
            capabilities!.SupportsParameter("title"),
            Is.True);
    }

    #endregion

    #region Missing or malformed module information

    [TestCase("[]")]
    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("\"edit\"")]
    [TestCase("[null]")]
    [TestCase("[{}]")]
    [TestCase("[{\"name\":\"edit\"}]")]
    [TestCase("[{\"name\":\"edit\",\"missing\":true}]")]
    [TestCase("[{\"name\":\"edit\",\"missing\":true,\"parameters\":[]}]")]
    [TestCase("[{\"name\":\"edit\",\"parameters\":null}]")]
    [TestCase("[{\"name\":\"edit\",\"parameters\":{}}]")]
    [TestCase("[{\"name\":\"edit\",\"parameters\":\"title\"}]")]
    [TestCase("[{\"name\":\"edit\",\"path\":null,\"parameters\":[]}]")]
    [TestCase("[{\"name\":\"edit\",\"path\":123,\"parameters\":[]}]")]
    [TestCase("[{\"name\":\"edit\",\"path\":\"\",\"parameters\":[]}]")]
    public void TryParse_InvalidModuleInformation_ReturnsFalse(
        string modulesJson)
    {
        string response =
            CreateResponse(modulesJson);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    #endregion

    #region Malformed parameter information

    [TestCase("[null]")]
    [TestCase("[123]")]
    [TestCase("[\"title\"]")]
    [TestCase("[{}]")]
    [TestCase("[{\"name\":null}]")]
    [TestCase("[{\"name\":123}]")]
    [TestCase("[{\"name\":true}]")]
    [TestCase("[{\"name\":{}}]")]
    [TestCase("[{\"name\":[]}]")]
    [TestCase("[{\"name\":\"\"}]")]
    [TestCase("[{\"name\":\" \"}]")]
    [TestCase("[{\"name\":\"\\t\"}]")]
    [TestCase("[{\"name\":\"title\"},{}]")]
    public void TryParse_InvalidParameterInformation_ReturnsFalse(
        string parametersJson)
    {
        string modulesJson = $$"""
            [
                {
                    "name": "edit",
                    "parameters": {{parametersJson}}
                }
            ]
            """;

        string response =
            CreateResponse(modulesJson);

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    #endregion

    #region Invalid API responses

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("not JSON")]
    [TestCase("<html>Error</html>")]
    [TestCase("{")]
    [TestCase("null")]
    [TestCase("[]")]
    [TestCase("123")]
    [TestCase("{}")]
    [TestCase("{\"paraminfo\":null}")]
    [TestCase("{\"paraminfo\":[]}")]
    [TestCase("{\"paraminfo\":{}}")]
    [TestCase("{\"error\":{\"code\":\"unknown_action\"}}")]
    [TestCase("{\"errors\":[{\"code\":\"unknown_action\"}]}")]
    public void TryParse_InvalidResponse_ReturnsFalse(
        string? response)
    {
        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [TestCase("error")]
    [TestCase("errors")]
    public void TryParse_ApiErrorWithValidModuleInformation_ReturnsFalse(
        string errorProperty)
    {
        string response = $$"""
            {
                "{{errorProperty}}": {},
                "paraminfo": {
                    "modules": [
                        {
                            "name": "edit",
                            "parameters": [
                                { "name": "title" }
                            ]
                        }
                    ]
                }
            }
            """;

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    [Test]
    public void TryParse_ExcessiveJsonDepth_ReturnsFalse()
    {
        string nestedJson =
            new string('[', 40) +
            "0" +
            new string(']', 40);

        string response = $$"""
            {
                "extra": {{nestedJson}},
                "paraminfo": {
                    "modules": [
                        {
                            "name": "edit",
                            "parameters": []
                        }
                    ]
                }
            }
            """;

        bool success =
            ApiModuleCapabilitiesParser.TryParse(
                response,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(success, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    #endregion

    #region Argument validation

    [Test]
    public void TryParse_WithNullModuleName_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                null!,
                out _));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    public void TryParse_WithBlankModuleName_ThrowsArgumentException(
        string moduleName)
    {
        Assert.Throws<ArgumentException>(() =>
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                moduleName,
                out _));
    }

    #endregion

    #region Snapshot independence

    [Test]
    public void TryParse_SeparateModules_ReturnsIndependentSnapshots()
    {
        bool mainSuccess =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "main",
                out ApiModuleCapabilities? main);

        bool editSuccess =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "edit",
                out ApiModuleCapabilities? edit);

        Assert.That(mainSuccess, Is.True);
        Assert.That(editSuccess, Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(main, Is.Not.SameAs(edit));

            Assert.That(
                main!.SupportsParameter("assertuser"),
                Is.True);

            Assert.That(
                main.SupportsParameter("baserevid"),
                Is.False);

            Assert.That(
                edit!.SupportsParameter("baserevid"),
                Is.True);

            Assert.That(
                edit.SupportsParameter("assertuser"),
                Is.False);
        });
    }

    [Test]
    public void TryParse_FailedParse_ClearsPreviousOutput()
    {
        bool initialSuccess =
            ApiModuleCapabilitiesParser.TryParse(
                ValidResponse,
                "edit",
                out ApiModuleCapabilities? capabilities);

        Assert.That(initialSuccess, Is.True);
        Assert.That(capabilities, Is.Not.Null);

        bool subsequentSuccess =
            ApiModuleCapabilitiesParser.TryParse(
                "{}",
                "edit",
                out capabilities);

        Assert.Multiple(() =>
        {
            Assert.That(subsequentSuccess, Is.False);
            Assert.That(capabilities, Is.Null);
        });
    }

    #endregion
}