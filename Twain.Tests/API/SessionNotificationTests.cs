using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Text.Json.Nodes;
using Twain.Core;
using Twain.Core.API;
using Twain.Tests.Infrastructure;

namespace Twain.Tests.API;

/// <summary>
/// Tests session notification publication, automated message
/// filtering and project-loading error reporting without
/// requiring a user interface or live wiki connection.
/// </summary>
[TestFixture]
[Category("Session")]
[Category("Notifications")]
[NonParallelizable]
public sealed class SessionNotificationTests
{
    #region Test infrastructure

    private const string WikiUrl =
        "https://example.invalid/w/";

    /// <summary>
    /// Creates a controlled session without contacting
    /// a live MediaWiki installation.
    /// </summary>
    private static Session CreateSession()
    {
        AsyncApiEdit editor = new(
            new ApiEdit(WikiUrl),
            new FakeApiEditModernOperations());

        return new Session(editor, null);
    }

    /// <summary>
    /// Collects notifications published by the supplied session.
    /// </summary>
    private static List<SessionNotificationEventArgs>
        CollectNotifications(Session session)
    {
        List<SessionNotificationEventArgs> notifications = new();

        session.NotificationRequested += (_, notification) =>
            notifications.Add(notification);

        return notifications;
    }

    #endregion

    #region Notification event arguments

    [TestCase(SessionNotificationSeverity.Information)]
    [TestCase(SessionNotificationSeverity.Warning)]
    [TestCase(SessionNotificationSeverity.Error)]
    public void EventArgs_PreservesNotificationDetails(
        SessionNotificationSeverity severity)
    {
        SessionNotificationEventArgs notification = new(
            "Test title",
            "Test message",
            severity);

        Assert.Multiple(() =>
        {
            Assert.That(
                notification.Title,
                Is.EqualTo("Test title"));

            Assert.That(
                notification.Message,
                Is.EqualTo("Test message"));

            Assert.That(
                notification.Severity,
                Is.EqualTo(severity));
        });
    }

    [Test]
    public void EventArgs_WhenTitleIsNull_Throws()
    {
        Assert.That(
            () => new SessionNotificationEventArgs(
                null!,
                "Message",
                SessionNotificationSeverity.Information),
            Throws.TypeOf<ArgumentNullException>());
    }

    [Test]
    public void EventArgs_WhenMessageIsNull_Throws()
    {
        Assert.That(
            () => new SessionNotificationEventArgs(
                "Title",
                null!,
                SessionNotificationSeverity.Information),
            Throws.TypeOf<ArgumentNullException>());
    }

    #endregion

    #region Notification publication

    [Test]
    public void Notification_IdentifiesOriginatingSession()
    {
        Session session = CreateSession();

        object? actualSender = null;

        session.NotificationRequested += (sender, _) =>
            actualSender = sender;

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "*",
                    "text": "Test notification"
                }
            ]
            """));

        Assert.That(
            actualSender,
            Is.SameAs(session));
    }

    [Test]
    public void Notification_WithoutSubscribers_DoesNotThrow()
    {
        Session session = CreateSession();

        Assert.DoesNotThrow(() =>
            session.JSONMessages(JsonNode.Parse("""
                [
                    {
                        "version": "*",
                        "text": "Test notification"
                    }
                ]
                """)));
    }

    [Test]
    public void Notification_IndependentSessionsRemainIsolated()
    {
        Session first = CreateSession();
        Session second = CreateSession();

        var firstNotifications =
            CollectNotifications(first);

        var secondNotifications =
            CollectNotifications(second);

        first.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "*",
                    "text": "First session"
                }
            ]
            """));

        Assert.Multiple(() =>
        {
            Assert.That(
                firstNotifications,
                Has.Count.EqualTo(1));

            Assert.That(
                secondNotifications,
                Is.Empty);
        });
    }

    [Test]
    public void Notification_AfterUnsubscribing_IsNotReceived()
    {
        Session session = CreateSession();

        int notificationCount = 0;

        EventHandler<SessionNotificationEventArgs> handler =
            (_, _) => notificationCount++;

        session.NotificationRequested += handler;
        session.NotificationRequested -= handler;

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "*",
                    "text": "Test notification"
                }
            ]
            """));

        Assert.That(notificationCount, Is.Zero);
    }

    #endregion

    #region Automated messages

    [Test]
    public void JSONMessages_WildcardVersion_PublishesInformation()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "*",
                    "text": "  Test message  "
                }
            ]
            """));

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        SessionNotificationEventArgs notification =
            notifications[0];

        Assert.Multiple(() =>
        {
            Assert.That(
                notification.Title,
                Is.EqualTo("Automated message"));

            Assert.That(
                notification.Message,
                Is.EqualTo("Test message"));

            Assert.That(
                notification.Severity,
                Is.EqualTo(
                    SessionNotificationSeverity.Information));
        });
    }

    [Test]
    public void JSONMessages_CurrentVersion_PublishesNotification()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        JsonArray messages = new()
        {
            new JsonObject
            {
                ["version"] = Session.AWBVersion,
                ["text"] = "Current version message"
            }
        };

        session.JSONMessages(messages);

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));
    }

    [Test]
    public void JSONMessages_DifferentVersion_DoesNotPublish()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "999.999.999.999",
                    "text": "Different version message"
                }
            ]
            """));

        Assert.That(notifications, Is.Empty);
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public void JSONMessages_RespectsEnabledSetting(
        bool enabled,
        int expectedCount)
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        JsonArray messages = new()
        {
            new JsonObject
            {
                ["version"] = "*",
                ["text"] = "Configured message",
                ["enabled"] = enabled
            }
        };

        session.JSONMessages(messages);

        Assert.That(
            notifications,
            Has.Count.EqualTo(expectedCount));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\r\n\t")]
    public void JSONMessages_EmptyMessage_DoesNotPublish(
        string message)
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        JsonArray messages = new()
        {
            new JsonObject
            {
                ["version"] = "*",
                ["text"] = message
            }
        };

        session.JSONMessages(messages);

        Assert.That(notifications, Is.Empty);
    }

    [TestCase("null")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("[null]")]
    [TestCase("[123]")]
    [TestCase("[{}]")]
    [TestCase("""[{"version":"*"}]""")]
    [TestCase("""[{"text":"Missing version"}]""")]
    public void JSONMessages_MissingOrUnsupportedContent_IsIgnored(
        string json)
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.JSONMessages(JsonNode.Parse(json));

        Assert.That(notifications, Is.Empty);
    }

    [Test]
    public void JSONMessages_VersionArray_MatchesApplicableVersion()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": ["999.999.999.999", "*"],
                    "text": "Applicable message"
                }
            ]
            """));

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));
    }

    [Test]
    public void JSONMessages_MultipleMessages_PreservesOrder()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.JSONMessages(JsonNode.Parse("""
            [
                {
                    "version": "*",
                    "text": "First"
                },
                {
                    "version": "*",
                    "text": "Second"
                },
                {
                    "version": "*",
                    "text": "Third"
                }
            ]
            """));

        Assert.That(
            notifications,
            Has.Count.EqualTo(3));

        Assert.Multiple(() =>
        {
            Assert.That(
                notifications[0].Message,
                Is.EqualTo("First"));

            Assert.That(
                notifications[1].Message,
                Is.EqualTo("Second"));

            Assert.That(
                notifications[2].Message,
                Is.EqualTo("Third"));
        });
    }

    #endregion

    #region Project-loading HTTP errors

    [TestCase(HttpStatusCode.Forbidden)]
    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    public void ProjectLoadHttpException_PublishesError(
        HttpStatusCode statusCode)
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        HttpRequestException exception = new(
            "Controlled HTTP failure.",
            null,
            statusCode);

        session.ShowProjectLoadHttpException(exception);

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                notifications[0].Title,
                Is.EqualTo("Error connecting to wiki"));

            Assert.That(
                notifications[0].Message,
                Is.EqualTo("Controlled HTTP failure."));

            Assert.That(
                notifications[0].Severity,
                Is.EqualTo(SessionNotificationSeverity.Error));
        });
    }

    [Test]
    public void ProjectLoadHttpException_Unauthorized_DoesNotPublish()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        HttpRequestException exception = new(
            "Authentication required.",
            null,
            HttpStatusCode.Unauthorized);

        session.ShowProjectLoadHttpException(exception);

        Assert.That(notifications, Is.Empty);
    }

    [Test]
    public void ProjectLoadHttpException_InnerException_PreservesDetails()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        HttpRequestException exception = new(
            "HTTP failure.",
            new InvalidOperationException(
                "Underlying connection failure."));

        session.ShowProjectLoadHttpException(exception);

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        Assert.That(
            notifications[0].Message,
            Is.EqualTo("Underlying connection failure."));
    }

    [Test]
    public void ProjectLoadHttpException_TlsFailure_PreservesBothMessages()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        HttpRequestException exception = new(
            "HTTP failure.",
            new AuthenticationException(
                "TLS authentication failure."));

        session.ShowProjectLoadHttpException(exception);

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        Assert.That(
            notifications[0].Message,
            Is.EqualTo(
                "HTTP failure. TLS authentication failure."));
    }

    #endregion

    #region General project-loading errors

    [Test]
    public void ProjectLoadException_PublishesErrorWithDetails()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.ShowProjectLoadException(
            new InvalidOperationException(
                "Controlled project-loading failure."));

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                notifications[0].Title,
                Is.EqualTo("Error connecting to wiki"));

            Assert.That(
                notifications[0].Severity,
                Is.EqualTo(SessionNotificationSeverity.Error));

            Assert.That(
                notifications[0].Message,
                Does.Contain(
                    "Error description: Controlled project-loading failure."));
        });
    }

    [Test]
    public void ProjectLoadException_InvalidUri_IncludesUrlGuidance()
    {
        Session session = CreateSession();

        var notifications =
            CollectNotifications(session);

        session.ShowProjectLoadException(
            new UriFormatException("Invalid URI."));

        Assert.That(
            notifications,
            Has.Count.EqualTo(1));

        Assert.Multiple(() =>
        {
            Assert.That(
                notifications[0].Message,
                Does.Contain("The wiki URL is not valid."));

            Assert.That(
                notifications[0].Message,
                Does.Contain("Error description: Invalid URI."));
        });
    }

    #endregion
}