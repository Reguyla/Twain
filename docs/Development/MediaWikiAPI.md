
# MediaWiki API

## 1. Overview

Twain uses MediaWiki APIs to communicate with
MediaWiki installations and perform article
editing, maintenance, analysis, and administrative
operations.

The MediaWiki Action API represents the principal
application interface used by Twain.

MediaWiki API integration supports:

- User authentication.
- User rights and permissions.
- Wiki configuration discovery.
- Article retrieval.
- Article editing.
- Revision retrieval.
- Article list generation.
- Redirect resolution.
- Page existence verification.
- Namespace discovery.
- Category discovery.
- Template discovery.
- CAPTCHA verification.
- Administrative operations.
- Watchlist operations.
- Site-specific application behavior.

Twain should remain a general-purpose MediaWiki
application rather than an application designed
exclusively for English Wikipedia.

MediaWiki installations may differ substantially
in configuration, installed extensions, available
API modules, permissions, authentication
requirements, and editing policies.

---

## 2. Technology Information

| Property | Value |
|----------|-------|
| Technology | MediaWiki API |
| Principal Interface | MediaWiki Action API |
| Additional Interface | MediaWiki REST API |
| Provider | MediaWiki development community |
| Principal Protocol | HTTPS |
| Principal Data Format | JSON |
| Historical Data Format | XML |
| Application Platform | .NET 10 |
| Principal Language | C# |
| Principal Project | Twain.Core |
| Website | https://www.mediawiki.org/ |
| API Documentation | https://www.mediawiki.org/wiki/API:Main_page |
| REST API Documentation | https://www.mediawiki.org/wiki/API:REST_API |
| Source Repository | https://github.com/wikimedia/mediawiki |
| Issue Tracking | https://phabricator.wikimedia.org/ |

MediaWiki API capabilities are determined by the
target MediaWiki installation.

The MediaWiki REST API represents a potential
additional integration interface and should not
be interpreted as an established Twain dependency.

### 2.1. Principal API Technologies

| Technology | Responsibility |
|------------|----------------|
| Action API | General MediaWiki queries and operations. |
| REST API | Resource-oriented MediaWiki operations. |
| HTTP | Application communication protocol. |
| HTTPS | Encrypted HTTP communication. |
| JSON | Structured API response representation. |
| XML | Historical API response representation. |
| Cookies | Authenticated session management. |
| Tokens | Authorization of applicable API operations. |
| OAuth | Delegated authorization where supported. |
| CentralAuth | Global account infrastructure on applicable wiki networks. |

---

## 3. Licensing and Usage Requirements

### 3.1. MediaWiki Licensing

MediaWiki is open-source software distributed
under the GNU General Public License, version 2
or later.

Communication with a MediaWiki API does not
independently change Twain's application licensing.

MediaWiki extensions and external services may
have separate licensing requirements.

### 3.2. Wiki Content Licensing

Content retrieved through MediaWiki APIs may
be subject to licensing requirements that differ
from the licensing of MediaWiki software.

Relevant considerations include:

- Text content licensing.
- Image and media licensing.
- Attribution requirements.
- Revision history requirements.
- Data reuse requirements.
- Site-specific terms of use.

Twain should not assume that every MediaWiki
installation uses Wikimedia content licensing.

### 3.3. API Usage Requirements

MediaWiki installations may establish requirements
concerning:

- Automated editing.
- Bot operation.
- Request frequency.
- Application identification.
- Authentication.
- Content retrieval.
- Administrative actions.
- External service access.

Twain should respect applicable technical
restrictions and site-specific usage requirements.

---

## 4. Historical Background

### 4.1. AutoWikiBrowser Origins

Twain originated from the AutoWikiBrowser
application.

Historical AutoWikiBrowser functionality included
extensive MediaWiki communication infrastructure
developed primarily around Wikipedia editing
and maintenance requirements.

Historical implementations included:

- API editing infrastructure.
- Wiki configuration retrieval.
- Article list providers.
- User authentication.
- XML response processing.
- Synchronous network operations.
- Background request infrastructure.
- Site-specific compatibility logic.
- Wikipedia-specific access restrictions.

### 4.2. Modernization Objectives

Twain's MediaWiki API modernization objectives
include:

- Improved asynchronous communication.
- Improved cancellation support.
- Improved structured response handling.
- Improved authentication management.
- Improved session isolation.
- Improved error classification.
- Improved CAPTCHA compatibility.
- Improved site configuration discovery.
- Reduced reliance on legacy networking APIs.
- Improved regression testing.
- Improved support for non-Wikimedia installations.
- Reduced dependence on Wikipedia-specific assumptions.

### 4.3. Incremental Modernization

MediaWiki communication infrastructure should
be modernized incrementally.

Existing functionality should remain available
while individual components are migrated toward
more maintainable implementations.

Historical compatibility should be retained
where it remains necessary.

---

## 5. Architectural Principles

### 5.1. Separation of Responsibilities

MediaWiki communication should distinguish
between:

- Network transport.
- API request construction.
- Authentication.
- Session management.
- Token management.
- Response parsing.
- Error interpretation.
- Site configuration.
- Permission evaluation.
- Application processing.
- User interaction.

These responsibilities should not be unnecessarily
combined within a single implementation.

### 5.2. Core Application Integration

MediaWiki communication primarily belongs
within Twain.Core.

Presentation components should interact with
appropriate application services and structured
results rather than independently implementing
MediaWiki request logic.

### 5.3. Conceptual Architecture

```mermaid
flowchart TD
    UI[Twain UI]
    SESSION[Article Editing Session]
    SERVICE[MediaWiki Services]
    AUTH[Authentication and Session Management]
    CONFIG[Site Configuration]
    TRANSPORT[HTTP Communication]
    API[MediaWiki API]

    UI --> SESSION
    SESSION --> SERVICE
    SERVICE --> AUTH
    SERVICE --> CONFIG
    SERVICE --> TRANSPORT
    TRANSPORT --> API
```

This diagram represents conceptual architectural
responsibilities rather than an authoritative
inventory of existing classes.

### 5.4. Existing Implementation Areas

Relevant Twain implementation areas include:

- AsyncApiEdit.
- ArticleEditingSession.
- ArticleList.
- ListProviderRegistry.
- RedirectResolver.
- Profile management.
- CAPTCHA challenge handling.
- Wiki configuration.
- Article processing.
- Administrative action handling.

Actual component responsibilities and dependencies
are determined by the current source code.

### 5.5. Architectural Objectives

Future API architecture should support:

- Reusable communication infrastructure.
- Independent testing.
- Structured request and response models.
- Consistent error handling.
- Cooperative cancellation.
- Site-specific capabilities.
- Authenticated session isolation.
- Appropriate diagnostic information.
- Incremental feature expansion.

---

## 6. Supported MediaWiki Environments

### 6.1. Overview

Twain should accommodate different MediaWiki
hosting environments where compatible API
functionality is available.

### 6.2. Wiki Environments

| Environment | Description |
|-------------|-------------|
| Wikimedia | Wikimedia Foundation-hosted projects. |
| Wikipedia | Wikimedia encyclopedia projects. |
| Wikidata | Structured knowledge base. |
| Wikimedia Commons | Shared media repository. |
| Wikisource | Free-content source text projects. |
| Wiktionary | Dictionary projects. |
| Wikivoyage | Travel guide projects. |
| Wikispecies | Biological species directory. |
| Miraheze | Independent MediaWiki hosting platform. |
| Fandom | Commercial wiki hosting platform. |
| Independent MediaWiki | Individually hosted MediaWiki installations. |
| Private MediaWiki | MediaWiki installations requiring restricted access. |

The inclusion of an environment in this table
does not establish complete compatibility with
every installation or feature.

### 6.3. Configuration Differences

MediaWiki installations may differ in:

- MediaWiki version.
- Installed extensions.
- API endpoint location.
- Authentication configuration.
- Available namespaces.
- User rights.
- Editing restrictions.
- CAPTCHA providers.
- AbuseFilter configuration.
- Rate limits.
- Content models.
- Language configuration.
- Redirect behavior.
- Administrative functionality.

### 6.4. Capability-based Behavior

Twain should determine available functionality
through site configuration, API responses,
and applicable user permissions.

Features should not be enabled solely because
a wiki belongs to a particular hosting network.

### 6.5. Compatibility Classification

Future compatibility documentation may distinguish:

- Fully validated functionality.
- Partially validated functionality.
- Expected compatibility.
- Unsupported functionality.
- Unknown compatibility.
- Site-specific restrictions.

Compatibility should be evaluated per feature
rather than through a single global compatibility
designation.

---

## 7. API Endpoint Management

### 7.1. Action API Endpoint

MediaWiki Action API endpoints commonly use
the api.php entry point.

An example endpoint is:

    https://en.wikipedia.org/w/api.php

Independent installations may use different
script paths.

Examples include:

    https://example.org/api.php
    https://example.org/w/api.php
    https://example.org/mediawiki/api.php

### 7.2. Endpoint Discovery

Endpoint management should account for:

- Server hostname.
- HTTPS configuration.
- Script path.
- Article path.
- Custom installation paths.
- Redirected endpoints.
- Site configuration.
- User-provided configuration.

Twain should not assume that every MediaWiki
installation uses the /w/ script path.

### 7.3. Endpoint Validation

Endpoint validation should distinguish between:

- Valid MediaWiki API endpoint.
- Invalid URL.
- Unavailable server.
- Authentication requirement.
- Unsupported API response.
- Access restriction.
- Incorrect script path.
- Non-MediaWiki service.

### 7.4. Site Identity

A MediaWiki installation should have an
appropriately defined identity for:

- Profile configuration.
- Authentication.
- Session management.
- Permission evaluation.
- Site configuration caching.
- Page identity.
- Diagnostic reporting.

Site identity should not rely exclusively on
a display name.

### 7.5. REST API Endpoints

MediaWiki REST API endpoints may use a path
such as:

    https://example.org/w/rest.php/v1/

REST API availability and supported routes
depend on the installation and MediaWiki
version.

REST API integration should be introduced
where it provides a demonstrated functional
or architectural benefit.

---

## 8. HTTP Communication

### 8.1. Overview

MediaWiki communication uses HTTP requests
and responses.

Twain's networking infrastructure should provide
consistent handling of:

- Request construction.
- Request execution.
- Response processing.
- Authentication cookies.
- Request headers.
- Timeouts.
- Cancellation.
- Error handling.
- Diagnostic information.

### 8.2. HTTP Methods

| Method | General Purpose |
|--------|-----------------|
| GET | Retrieval of information where supported. |
| POST | Submission of applicable API operations and data. |

State-changing MediaWiki Action API operations
generally require POST requests.

Sensitive authentication information and
authorization tokens should not be unnecessarily
included in URLs.

### 8.3. HttpClient

Modern .NET provides HttpClient for HTTP
communication.

Twain should continue modernizing applicable
legacy networking implementations toward
maintainable HTTP communication infrastructure.

### 8.4. Connection Management

HTTP client and handler configuration should
account for:

- Connection reuse.
- DNS changes.
- Cookie management.
- Session isolation.
- Proxy configuration.
- Request timeouts.
- Cancellation.
- Resource ownership.

### 8.5. HTTPS

HTTPS should be preferred wherever supported.

Normal certificate validation should remain
enabled.

Certificate validation failures should not
be bypassed as a routine compatibility
mechanism.

### 8.6. Application Identification

MediaWiki requests should include appropriate
application identification.

An illustrative User-Agent is:

    Twain/3.0.8 (+https://github.com/Reguyla/Twain)

Actual application identification should be
generated from authoritative version and
repository information.

Application identification should comply with
applicable API usage requirements.

### 8.7. Request Encoding

Request construction should correctly handle:

- Unicode text.
- Reserved URL characters.
- Form encoding.
- Article titles.
- Wikitext.
- Edit summaries.
- Authentication parameters.
- Continuation values.
- CAPTCHA responses.

Request values should not be assembled through
unsafe string concatenation where appropriate
encoding mechanisms are available.

---

## 9. Action API Fundamentals

### 9.1. Request Structure

MediaWiki Action API requests generally include
an action parameter identifying the requested
operation.

An illustrative request is:

    action=query
    &meta=siteinfo
    &format=json
    &formatversion=2

### 9.2. Principal Actions

| Action | General Responsibility |
|--------|------------------------|
| query | Retrieve MediaWiki information. |
| login | Perform applicable login operations. |
| clientlogin | Perform interactive login operations. |
| logout | Terminate an authenticated session. |
| edit | Create or modify page content. |
| parse | Parse MediaWiki content. |
| compare | Compare revisions or content. |
| expandtemplates | Expand template expressions. |
| move | Move or rename pages. |
| delete | Delete pages. |
| protect | Modify page protection. |
| rollback | Perform an authorized rollback. |
| watch | Modify applicable watchlist state. |
| purge | Request cache invalidation. |
| paraminfo | Retrieve API module parameter information. |
| help | Retrieve API module documentation. |

Not every action is currently implemented
within Twain.

### 9.3. Query Module Types

| Parameter | Responsibility |
|-----------|----------------|
| prop | Retrieve properties associated with pages. |
| list | Retrieve collections of information. |
| meta | Retrieve site, user, or other metadata. |
| generator | Generate pages for additional query processing. |

### 9.4. Response Formats

MediaWiki supports multiple API response formats.

JSON should generally be preferred for modern
Twain API implementations.

Historical XML processing may remain necessary
within compatibility components.

### 9.5. Format Versions

MediaWiki supports different JSON response
format versions.

Modern implementations should evaluate
formatversion=2 where supported.

Response format changes must account for
differences in response structure and existing
parser compatibility.

### 9.6. API Module Discovery

The paraminfo and help actions may provide
information about supported API modules and
parameters.

Capability discovery may be useful when
supporting installations with different
MediaWiki versions or extensions.

---

## 10. Site Configuration

### 10.1. Overview

Site configuration provides information
necessary for correct MediaWiki interaction.

Relevant information may include:

- Site name.
- MediaWiki version.
- Server identity.
- Script path.
- Article path.
- Wiki language.
- Namespace definitions.
- Namespace aliases.
- Interwiki mappings.
- Available extensions.
- Content models.
- Site restrictions.

### 10.2. Site Information Requests

The siteinfo query module provides access
to applicable site configuration.

An illustrative request is:

    action=query
    &meta=siteinfo
    &siprop=general|namespaces|namespacealiases
    &format=json

### 10.3. Namespace Discovery

Namespaces should be determined from the
target wiki rather than assumed from English
Wikipedia configuration.

Namespace handling should account for:

- Numeric namespace identifiers.
- Localized namespace names.
- Canonical namespace names.
- Namespace aliases.
- Custom namespaces.
- Subject namespaces.
- Associated talk namespaces.

### 10.4. Language Configuration

Wiki language configuration may influence:

- Article title handling.
- Namespace recognition.
- Sorting.
- General Fixes.
- Article Alerts.
- Tagger behavior.
- Maintenance templates.
- Formatting rules.

Wiki language should remain distinguishable
from application interface language and
individual article language.

### 10.5. Extension Discovery

Installed extensions may affect:

- Authentication.
- CAPTCHA requirements.
- AbuseFilter behavior.
- Content models.
- Global account functionality.
- Wikibase integration.
- Administrative operations.
- Available API modules.

Extension availability does not independently
establish that the current user may use all
associated functionality.

### 10.6. Configuration Caching

Site configuration may be cached to reduce
unnecessary API requests.

Caching should account for:

- Wiki identity.
- Configuration freshness.
- Session requirements.
- Configuration changes.
- Cache invalidation.
- Memory consumption.

---

## 11. Authentication

### 11.1. Overview

Authentication establishes an authenticated
MediaWiki user session.

Authentication mechanisms vary according
to site configuration and installed extensions.

### 11.2. Authentication Mechanisms

| Mechanism | Description |
|-----------|-------------|
| Anonymous Access | API access without authentication. |
| Login | Applicable MediaWiki login mechanism. |
| ClientLogin | Interactive authentication mechanism. |
| Bot Password | Application-specific credentials where supported. |
| OAuth | Delegated authorization where supported. |
| CentralAuth | Global account infrastructure on applicable networks. |
| Extension-specific Authentication | Additional site-specific mechanisms. |

These mechanisms represent possible MediaWiki
capabilities rather than a declaration that
Twain implements all of them.

### 11.3. Login Tokens

Applicable login operations require a login
token obtained through the API.

Login tokens should be associated with the
appropriate authentication session.

### 11.4. Authentication Results

Authentication results should distinguish
between:

- Successful authentication.
- Invalid credentials.
- Additional authentication required.
- CAPTCHA challenge.
- Authentication restriction.
- Account restriction.
- Session failure.
- Network failure.
- Unsupported authentication mechanism.

### 11.5. Multi-factor Authentication

Some installations may require additional
authentication factors.

Twain should not attempt to bypass
multi-factor authentication requirements.

Future support should follow the authentication
mechanisms officially supported by the
target installation.

### 11.6. Session Verification

A successful login response should be
followed by appropriate verification of
the authenticated user identity and
applicable site permissions.

### 11.7. Logout

Logout should appropriately terminate
or clear the applicable authenticated
session.

Session termination should account for:

- Authentication cookies.
- Cached tokens.
- User identity.
- Site-specific permissions.
- Pending operations.
- Session-specific caches.

---

## 12. Profiles and Global Accounts

### 12.1. Overview

Twain profiles provide configuration
associated with MediaWiki access.

Profiles may include:

- Account identity.
- Wiki configuration.
- Authentication preferences.
- Credential references.
- Recently used sites.
- Applicable profile metadata.

### 12.2. Profile Identity

Profile identity should remain distinguishable
from:

- Wiki identity.
- Authenticated session identity.
- Global account identity.
- Local wiki account identity.
- User rights.

### 12.3. Wikimedia Global Accounts

Wikimedia uses CentralAuth infrastructure
to support global accounts across applicable
Wikimedia projects.

Future Twain profile architecture should
support global account-centric configuration
where appropriate.

A conceptual Wikimedia profile may allow
selection of:

- English Wikipedia.
- Other language Wikipedias.
- Wikidata.
- Wikimedia Commons.
- Wikisource.
- Wikispecies.
- Other Wikimedia projects.

### 12.4. Site-specific Sessions

A global account does not establish identical
permissions across every associated wiki.

Twain must evaluate the authenticated user's
permissions independently for each site.

### 12.5. Recently Used Sites

Future profile functionality may maintain
a limited history of recently used sites.

This may improve navigation between
frequently accessed MediaWiki installations.

### 12.6. Credential Storage

Authentication credentials should be
stored using appropriate protected
credential storage.

Profile metadata and authentication secrets
should remain separate where practical.

### 12.7. Profile Modernization

Global account-centric profiles, cross-platform
credential storage, and legacy profile
migration remain separate development
workstreams.

---

## 13. Session and Token Management

### 13.1. Overview

Authenticated MediaWiki operations may
require session cookies and operation-specific
tokens.

### 13.2. Token Types

| Token | General Responsibility |
|-------|------------------------|
| Login | Applicable login operations. |
| CSRF | Authorization of applicable state-changing operations. |
| Rollback | Applicable rollback operations. |
| Watch | Applicable watchlist operations. |
| Other Tokens | Additional API-specific operations. |

Token availability and requirements depend
on the MediaWiki version and operation.

### 13.3. Token Retrieval

Tokens may be retrieved through the
tokens query module.

An illustrative request is:

    action=query
    &meta=tokens
    &type=csrf
    &format=json

### 13.4. Token Lifetime

Tokens should be associated with the
appropriate authenticated session.

Tokens should not be assumed to remain
valid following:

- Logout.
- Authentication changes.
- Session expiration.
- Account switching.
- Applicable site switching.
- Session invalidation.

### 13.5. Invalid Tokens

Invalid or expired token responses may
require token refresh.

Token refresh and operation retry should
be controlled to avoid repeated failures
or unintended duplicate operations.

### 13.6. Session Isolation

Session-specific information must not
unintentionally propagate between unrelated
accounts or MediaWiki installations.

Relevant information includes:

- Authentication cookies.
- CSRF tokens.
- User identity.
- User rights.
- Block information.
- Pending edits.
- Authentication state.
- Site-specific configuration.

### 13.7. Sensitive Information

Authentication tokens and session cookies
should not be exposed through ordinary
diagnostic output.

---

## 14. User Rights and Permissions

### 14.1. Overview

MediaWiki permissions determine whether
a user may perform applicable operations.

Permissions may depend on:

- User groups.
- Individual user rights.
- Page protection.
- Account restrictions.
- Site restrictions.
- Namespace restrictions.
- Extension configuration.
- Authentication state.

### 14.2. User Information

The userinfo query module provides
information about the current user.

An illustrative request is:

    action=query
    &meta=userinfo
    &uiprop=groups|rights|blockinfo
    &format=json

### 14.3. Rights-based Evaluation

Application functionality should generally
be evaluated using applicable user rights
rather than relying exclusively on group
names.

Different installations may assign
permissions through different groups.

### 14.4. Representative Rights

| Right | General Responsibility |
|-------|------------------------|
| read | Read applicable wiki content. |
| edit | Edit applicable pages. |
| createpage | Create applicable pages. |
| createtalk | Create applicable talk pages. |
| move | Move applicable pages. |
| delete | Delete applicable pages. |
| protect | Modify page protection. |
| rollback | Perform applicable rollback operations. |
| bot | Use applicable bot functionality. |
| apihighlimits | Use applicable increased API limits. |
| patrol | Perform applicable patrol operations. |
| block | Perform applicable user blocking operations. |

Actual authorization remains subject to
MediaWiki server-side evaluation.

### 14.5. Site-specific Permissions

Permissions obtained from one wiki must
not be assumed to apply to another wiki.

For example, an account may possess:

- Administrator rights on one wiki.
- Bot rights on another wiki.
- Ordinary editing rights on another wiki.
- Restricted access on another wiki.

### 14.6. Blocks and Restrictions

Twain must respect applicable:

- Site-wide blocks.
- Partial blocks.
- Page restrictions.
- Namespace restrictions.
- Editing restrictions.
- Global restrictions.
- Account restrictions.

A block or restriction must not be
circumvented through alternative application
request mechanisms.

### 14.7. Permission Refresh

Permissions may change during an
authenticated session.

Server-side authorization failures should
remain authoritative even when cached
permission information indicates that
an operation may be available.

### 14.8. Application Access Policies

Wiki-specific policies governing the use
of automated editing applications should
remain distinguishable from MediaWiki
technical permissions.

Historical AutoWikiBrowser access controls
should not automatically be applied to
unrelated MediaWiki installations.

---

## 15. Page Identity and Titles

### 15.1. Overview

MediaWiki pages may be identified through:

- Page title.
- Page ID.
- Namespace identifier.
- Revision ID.
- Wiki identity.

### 15.2. Page Titles

Page title handling should account for:

- Namespace prefixes.
- Namespace aliases.
- Spaces and underscores.
- Title normalization.
- Language-specific conversion.
- Invalid title characters.
- Section fragments.
- Interwiki prefixes.

### 15.3. Page IDs

Page IDs identify pages within a particular
MediaWiki installation.

A page ID must not be treated as globally
unique across unrelated wikis.

### 15.4. Revision IDs

Revision IDs identify revisions within
a particular MediaWiki installation.

Revision identity should remain associated
with the appropriate wiki.

### 15.5. Title Normalization

MediaWiki may normalize requested titles.

Twain should preserve relevant distinctions
between:

- Original requested title.
- Normalized title.
- Converted title.
- Redirect destination.
- Resolved page identity.

### 15.6. Missing Pages

Missing pages should remain distinguishable
from:

- Invalid titles.
- Interwiki links.
- Unavailable pages.
- Restricted pages.
- Unconfirmed page existence.
- Network failures.

A failed request must not automatically
be interpreted as confirmation that a
page does not exist.

---

## 16. Article Retrieval

### 16.1. Overview

Article retrieval provides the source
content required for editing, analysis,
and maintenance operations.

### 16.2. Revision Retrieval

The revisions query module provides
access to applicable revision information.

An illustrative request is:

    action=query
    &prop=revisions
    &titles=Example
    &rvprop=ids|timestamp|content
    &rvslots=main
    &format=json
    &formatversion=2

### 16.3. Revision Metadata

Relevant revision information may include:

- Revision ID.
- Parent revision ID.
- Timestamp.
- User identity.
- Edit summary.
- Content model.
- Content format.
- Revision content.
- Revision visibility.

### 16.4. Multi-content Revisions

Modern MediaWiki supports revisions
containing multiple content slots.

Twain should account for applicable
slot-based content structures.

The main content slot should not be
assumed to represent every possible
content model or editing requirement.

### 16.5. Content Models

MediaWiki pages may use content models
other than ordinary wikitext.

Examples include:

- Wikitext.
- JSON.
- JavaScript.
- CSS.
- Scribunto Lua.
- Wikibase entity content.
- Extension-defined content models.

Wikitext-specific processing must not
be applied indiscriminately to other
content models.

### 16.6. Article Editing Session

An article editing session should
preserve sufficient information to
associate:

- Original article content.
- Current edited content.
- Page identity.
- Original revision identity.
- Editing context.
- Edit summary.
- Applicable processing results.
- Pending save state.

### 16.7. Retrieval Failures

Article retrieval failures should
distinguish between:

- Missing page.
- Invalid title.
- Restricted content.
- Unsupported content model.
- Network failure.
- API error.
- Cancellation.

---

## 17. Article Editing

### 17.1. Overview

The edit action provides functionality
for creating and modifying applicable
MediaWiki pages.

### 17.2. Edit Request Information

An edit request may include:

- Page title or page ID.
- Updated content.
- Edit summary.
- CSRF token.
- Base revision information.
- Base timestamp.
- Start timestamp.
- Minor edit preference.
- Bot edit preference.
- Watchlist preference.
- Section information.
- Applicable CAPTCHA response.
- Applicable edit tags.

### 17.3. Illustrative Edit Parameters

    action=edit
    &title=Example
    &text=Updated article content
    &summary=Example maintenance edit
    &token=CSRF_TOKEN
    &baserevid=123456
    &format=json

This example is illustrative and does
not represent an executable authenticated
request.

### 17.4. Edit Validation

Before submitting an edit, Twain should
evaluate applicable:

- Article identity.
- Authenticated session.
- User permissions.
- Content model.
- Pending article changes.
- Edit summary.
- Processing state.
- Cancellation state.
- User confirmation requirements.

### 17.5. Edit Results

Edit results should distinguish between:

- Successful edit.
- Successful page creation.
- No change.
- Edit conflict.
- Permission failure.
- Protected page.
- CAPTCHA challenge.
- AbuseFilter warning.
- AbuseFilter rejection.
- Invalid token.
- Rate limitation.
- Network failure.
- Unexpected API response.

### 17.6. Edit Confirmation

A successful HTTP response does not
independently establish a successful
MediaWiki edit.

The applicable API response must be
evaluated before recording the operation
as successful.

### 17.7. No-change Operations

An edit that does not modify the page
should remain distinguishable from an
edit that creates a new revision.

Application statistics should account
for this distinction where practical.

### 17.8. Edit Statistics

Potential editing statistics include:

- Attempted edits.
- Successful edits.
- Created pages.
- No-change operations.
- Skipped pages.
- Failed edits.
- Cancelled operations.
- Administrative actions.

Statistics should reflect confirmed
operation results.

---

## 18. Edit Conflict Management

### 18.1. Overview

An edit conflict may occur when page
content changes after Twain retrieves
the original revision.

### 18.2. Conflict Detection

Applicable edit requests should include
revision or timestamp information
required for appropriate server-side
conflict detection.

### 18.3. Conflict Handling

When an edit conflict occurs, Twain
should preserve:

- Original article content.
- Locally modified content.
- Original revision information.
- Edit summary.
- Relevant processing results.
- Conflict information.

### 18.4. Conflict Resolution

Potential conflict resolution approaches
include:

- Reloading the current revision.
- Comparing local and remote changes.
- Reapplying applicable processing.
- User-assisted conflict resolution.
- Skipping the affected article.

Automatic conflict resolution should
not silently overwrite unrelated
concurrent edits.

### 18.5. Retry Restrictions

An edit conflict should not be treated
as an ordinary transient network failure.

Retries require appropriate evaluation
of the current page state.

---

## 19. CAPTCHA Integration

### 19.1. Overview

MediaWiki installations may require
CAPTCHA verification for applicable
authentication or editing operations.

CAPTCHA requirements may depend on:

- Site configuration.
- User permissions.
- Account age.
- Authentication state.
- Edit characteristics.
- External link additions.
- Anti-abuse rules.
- Installed extensions.

### 19.2. CAPTCHA Providers

| Provider | Description |
|----------|-------------|
| SimpleCaptcha | Basic CAPTCHA challenge. |
| FancyCaptcha | Image-based CAPTCHA challenge. |
| QuestyCaptcha | Question-based CAPTCHA challenge. |
| hCaptcha | External interactive CAPTCHA service. |
| Turnstile | Cloudflare verification service. |
| Other Providers | Additional extension-defined challenges. |

Provider availability and integration
requirements depend on the target wiki.

### 19.3. Twain CAPTCHA Infrastructure

Relevant Twain components include:

- CaptchaChallenge.
- CaptchaException.
- CaptchaPendingEdit.
- CaptchaResponse.
- CaptchaWindow.
- CaptchaViewModel.
- CaptchaVerificationRequested.

These components support separation
between API challenge handling and
user-facing verification.

### 19.4. Conceptual CAPTCHA Workflow

```mermaid
flowchart TD
    EDIT[Submit Edit]
    RESULT{API Result}
    SUCCESS[Confirm Successful Edit]
    CHALLENGE[Preserve Pending Edit]
    DISPLAY[Display CAPTCHA Challenge]
    USER{User Response}
    RETRY[Submit Pending Edit with Response]
    CANCEL[Cancel Verification]
    ERROR[Handle Other API Result]

    EDIT --> RESULT
    RESULT -->|Success| SUCCESS
    RESULT -->|CAPTCHA Required| CHALLENGE
    RESULT -->|Other Result| ERROR
    CHALLENGE --> DISPLAY
    DISPLAY --> USER
    USER -->|Completed| RETRY
    USER -->|Cancelled| CANCEL
    RETRY --> RESULT
```

### 19.5. Pending Edit Preservation

When a CAPTCHA challenge interrupts
an edit, Twain should preserve the
information required to continue the
original operation safely.

Relevant information includes:

- Target wiki.
- Authenticated session.
- Article identity.
- Updated article content.
- Edit summary.
- Original revision information.
- Applicable edit preferences.
- CAPTCHA challenge identity.

CAPTCHA verification should not
unintentionally rerun article processing
or discard existing user modifications.

### 19.6. Challenge Representation

A CAPTCHA challenge model should
represent applicable:

- Provider type.
- Challenge identifier.
- Challenge URL.
- Image URL.
- Question text.
- Provider-specific metadata.
- Verification requirements.

Provider-specific information should
remain distinguishable from common
challenge information.

### 19.7. Response Representation

CAPTCHA responses should be associated
with the appropriate challenge and
pending operation.

Different CAPTCHA providers may require
different response parameters.

Response construction should follow
the requirements of the actual
MediaWiki extension and provider.

### 19.8. Image-based CAPTCHA

Image-based CAPTCHA functionality
may require:

- Challenge image retrieval.
- User-visible image presentation.
- Text response entry.
- Challenge refresh.
- Response submission.
- Incorrect response handling.
- Cancellation.

### 19.9. Question-based CAPTCHA

Question-based CAPTCHA functionality
may require:

- Question presentation.
- User response entry.
- Response validation.
- Challenge refresh.
- Cancellation.

### 19.10. External Interactive CAPTCHA

External CAPTCHA providers may require
browser-based verification.

Relevant considerations include:

- Provider-supported integration.
- Approved origins.
- Site configuration.
- Browser compatibility.
- Challenge expiration.
- Verification token handling.
- User interaction.
- Secure response submission.

External CAPTCHA integration must
follow officially supported provider
and MediaWiki extension mechanisms.

Twain must not attempt to bypass
CAPTCHA requirements.

### 19.11. hCaptcha Integration

hCaptcha integration is particularly
relevant to Wikimedia installations
using applicable CAPTCHA infrastructure.

Twain includes preliminary infrastructure
for representing and submitting applicable
hCaptcha responses.

End-to-end compatibility remains dependent
on verified integration requirements
and testing against an appropriate
MediaWiki environment.

### 19.12. Turnstile Integration

Turnstile may be available through
applicable MediaWiki extensions.

Support requires investigation of:

- Extension-specific API behavior.
- Challenge presentation requirements.
- Browser integration.
- Verification response parameters.
- Challenge lifetime.
- Error handling.

### 19.13. CAPTCHA Cancellation

Users should be able to cancel an
applicable CAPTCHA verification operation.

Cancellation should:

- Stop the verification attempt.
- Avoid submitting an unverified response.
- Preserve appropriate editing state.
- Avoid recording an unsuccessful edit
  as successful.
- Return control to the user.

### 19.14. Incorrect Responses

Incorrect or expired CAPTCHA responses
should be handled without losing
the original pending edit.

Repeated verification attempts should
remain controlled and user-directed.

### 19.15. Provider Compatibility

| Provider | Current Development Status |
|----------|----------------------------|
| SimpleCaptcha | Requires implementation and compatibility verification. |
| FancyCaptcha | Initial user interface implemented. |
| QuestyCaptcha | Additional development and verification required. |
| hCaptcha | Preliminary response infrastructure; end-to-end integration unverified. |
| Turnstile | Additional development and verification required. |

This table represents the development
baseline at the time of documentation.

Actual compatibility must be confirmed
through appropriate testing.

### 19.16. CAPTCHA Regression Testing

Relevant regression coverage includes:

- Challenge recognition.
- Challenge model construction.
- Provider identification.
- Response parameter construction.
- Pending edit preservation.
- Successful verification handling.
- Incorrect response handling.
- Expired challenge handling.
- Cancellation.
- Session isolation.
- Repeated challenge handling.
- Unsupported provider handling.

Automated tests should use controlled
challenge fixtures rather than attempting
to solve live CAPTCHA challenges.

---

## 20. AbuseFilter and Editing Restrictions

### 20.1. Overview

MediaWiki installations may use AbuseFilter
or other anti-abuse extensions to evaluate
editing operations.

### 20.2. Possible Results

Applicable results may include:

- Warning.
- Edit rejection.
- Rate limitation.
- Additional verification requirement.
- Account restriction.
- Edit tagging.
- Other extension-defined behavior.

### 20.3. Warning Handling

An AbuseFilter warning should be presented
with sufficient context for the user
to understand the applicable restriction.

Where the server permits an informed
resubmission, Twain should preserve
the original edit and require appropriate
user interaction.

### 20.4. Rejection Handling

An AbuseFilter rejection must not be
circumvented through automatic retries
or alternative request construction.

### 20.5. Error Classification

AbuseFilter responses should remain
distinguishable from:

- CAPTCHA challenges.
- Spam blacklist failures.
- Protected page failures.
- Account restrictions.
- Network failures.
- Ordinary edit conflicts.

### 20.6. Notifications

Future notification infrastructure may
support configurable notifications
for applicable:

- AbuseFilter warnings.
- AbuseFilter rejections.
- Spam filter failures.
- Account restrictions.
- CAPTCHA challenges.

---

## 21. API Continuation

### 21.1. Overview

MediaWiki may return large query results
through multiple responses.

Continuation information identifies how
to retrieve additional results.

### 21.2. Continuation Handling

Continuation processing should:

- Read continuation values from the response.
- Preserve applicable request parameters.
- Submit the returned continuation values.
- Process the next response.
- Continue until the requested limit or
  result completion is reached.

### 21.3. Continuation Values

Continuation values should generally
be treated as opaque API-provided data.

Twain should not unnecessarily construct
or modify continuation values.

### 21.4. Cancellation

Long-running continued queries should
support cancellation.

Cancellation should avoid initiating
additional requests once cancellation
has been observed.

### 21.5. Result Limits

Continuation handling should respect:

- User-requested result limits.
- Server-defined limits.
- Available permissions.
- Application resource requirements.
- Cancellation.
- Rate limitations.

### 21.6. Partial Results

Interrupted queries may produce partial
results.

The application should distinguish
between complete and incomplete result
sets where relevant.

### 21.7. Duplicate Results

List generation should account for
possible duplicate entries.

Duplicate handling should preserve
the intended list provider behavior
and user requirements.

---

## 22. List Providers

### 22.1. Overview

List providers generate collections
of pages for subsequent editing,
analysis, or maintenance.

Twain uses a list provider architecture
to organize applicable list generation
functionality.

### 22.2. Representative API Modules

| API Module | General Responsibility |
|------------|------------------------|
| allpages | Retrieve pages within a namespace. |
| categorymembers | Retrieve category members. |
| backlinks | Retrieve pages linking to a target. |
| embeddedin | Retrieve pages transcluding a target. |
| redirects | Retrieve redirect information. |
| search | Retrieve search results. |
| random | Retrieve random pages. |
| recentchanges | Retrieve recent wiki changes. |
| usercontribs | Retrieve user contributions. |
| watchlist | Retrieve applicable watchlist information. |
| allcategories | Retrieve categories. |
| allusers | Retrieve user information. |
| logevents | Retrieve applicable log events. |
| imageusage | Retrieve pages using a file. |
| exturlusage | Retrieve applicable external URL usage. |
| protectedtitles | Retrieve protected title information. |

This table includes potential API
capabilities and does not establish
that every module has a corresponding
Twain list provider.

### 22.3. Provider Architecture

Relevant Twain components include:

- ArticleList.
- ListProviderRegistry.
- Individual list provider implementations.
- List generation cancellation.
- List presentation infrastructure.

### 22.4. Provider Configuration

List providers may require:

- Target page.
- Category.
- Namespace.
- Username.
- Search expression.
- Date range.
- Result limit.
- Redirect preference.
- Additional provider-specific options.

### 22.5. Recursive List Generation

Some list generation operations may
require recursive processing.

Recursive processing should account for:

- Previously visited pages or categories.
- Cyclic relationships.
- Maximum depth.
- Result limits.
- Duplicate results.
- Cancellation.
- Request frequency.

### 22.6. List Provider Modernization

List provider modernization should
continue incrementally.

Objectives include:

- Consistent provider registration.
- Improved asynchronous processing.
- Improved cancellation.
- Improved continuation handling.
- Improved error reporting.
- Improved configuration.
- Expanded API capabilities.
- Improved regression testing.

---

## 23. Redirect Resolution

### 23.1. Overview

MediaWiki redirects associate one
page title with another destination.

Redirect resolution supports:

- Article navigation.
- Wikilink analysis.
- Redirect identification.
- Target verification.
- Maintenance processing.
- Potential link correction.

### 23.2. API-based Resolution

MediaWiki queries may request applicable
redirect resolution using the redirects
parameter.

An illustrative request is:

    action=query
    &titles=Example redirect
    &redirects=1
    &format=json

### 23.3. Redirect Resolution Models

Relevant Twain redirect information
may include:

- OriginalTitle.
- NormalizedTitle.
- ConvertedTitle.
- TargetTitle.
- TargetFragment.
- SourceNamespace.
- TargetNamespace.
- DestinationStatus.
- Steps.
- IsRedirect.
- WasNormalized.
- WasConverted.

### 23.4. Redirect Chains

Redirect resolution should account for:

- Direct redirects.
- Multiple redirect steps.
- Section redirects.
- Missing destinations.
- Invalid destinations.
- Redirect loops.
- Interwiki destinations.
- Unconfirmed destinations.

### 23.5. Redirect Batching

Multiple page titles may be evaluated
within a single API request where
supported.

Batch size should account for applicable
API limits and user permissions.

### 23.6. Follow Redirects Preference

Twain's redirect-following preference
should remain distinguishable from
redirect analysis.

Identifying a redirect does not
independently require changing the
article being processed or modifying
the associated wikilink.

### 23.7. Non-destructive Resolution

Redirect resolution should provide
structured information without implicitly
modifying original article content.

---

## 24. Wikilink and Page Existence Analysis

### 24.1. Overview

Wikilink analysis combines local
wikitext analysis with applicable
MediaWiki information.

### 24.2. Local Analysis

Local wikilink analysis may identify:

- Original link text.
- Target title.
- Display text.
- Section fragment.
- Namespace.
- Link position.
- Leading colon.
- Interwiki prefix.
- Duplicate occurrences.
- Protected text regions.

### 24.3. API-assisted Analysis

MediaWiki API requests may provide:

- Page existence.
- Normalized titles.
- Redirect destinations.
- Namespace information.
- Interwiki information.
- Applicable page metadata.

### 24.4. Destination Classification

Potential destination classifications
include:

- Existing page.
- Missing page.
- Invalid title.
- Interwiki destination.
- Redirect destination.
- Unconfirmed destination.

### 24.5. Redlink Identification

A redlink represents an applicable
link to a missing local page.

Redlink identification should be
based on confirmed page existence
information.

Network failures and unavailable
responses must not be classified
as confirmed redlinks.

### 24.6. Duplicate Link Analysis

Duplicate link analysis may distinguish
between:

- Identical original link text.
- Identical normalized targets.
- Redirects to a common destination.
- Different section fragments.
- Different display text.

### 24.7. Page Existence Caching

Page existence information may be
cached to reduce unnecessary requests.

Cache entries should account for:

- Wiki identity.
- Page identity.
- Result freshness.
- Redirect behavior.
- Confirmed and unconfirmed results.

### 24.8. Future Development

Wikilink analysis may support:

- Redirect highlighting.
- Redlink highlighting.
- Duplicate link counts.
- Sorting.
- Filtering.
- Configurable result presentation.
- Navigation to source occurrences.
- User-directed link correction.

Wikilink analysis modernization remains
a separate development workstream.

---

## 25. Article Parsing and Preview

### 25.1. Overview

MediaWiki provides server-side parsing
capabilities through applicable APIs.

These capabilities may support:

- Article preview.
- Rendered content retrieval.
- Template expansion.
- Section discovery.
- Parser warning retrieval.
- Content analysis.

### 25.2. Parse Action

An illustrative parse request is:

    action=parse
    &title=Example
    &text=Example wikitext
    &contentmodel=wikitext
    &prop=text|sections
    &format=json

### 25.3. Preview Context

Accurate article preview may depend on:

- Target wiki.
- Page title.
- Namespace.
- Content model.
- Wiki language.
- Installed extensions.
- Template availability.
- Site configuration.

### 25.4. Template Expansion

The expandtemplates action may provide
applicable template expansion.

Template expansion may be useful
for analysis but should not automatically
replace original article wikitext.

### 25.5. Rendered Content Security

Rendered MediaWiki content should be
treated as externally supplied content.

Embedded browser integration should
account for:

- Navigation restrictions.
- External resources.
- Script execution.
- Application communication boundaries.
- Authentication information.
- Untrusted content.

Additional information is available in:

[WebView2.md](WebView2.md)

### 25.6. Preview and Edit Separation

Preview operations should not modify
the corresponding wiki page.

Rendering a proposed edit must remain
distinguishable from submitting that
edit.

---

## 26. Revision Comparison

### 26.1. Overview

MediaWiki provides revision comparison
functionality through the compare action.

Twain also provides local comparison
functionality for reviewing proposed
article changes.

### 26.2. Comparison Types

| Comparison | Description |
|------------|-------------|
| Local Comparison | Compare original and locally modified article text. |
| Revision Comparison | Compare existing MediaWiki revisions. |
| Remote Content Comparison | Compare applicable local and server-side content. |
| Conflict Comparison | Evaluate changes associated with an edit conflict. |

### 26.3. Compare Action

An illustrative request is:

    action=compare
    &fromrev=123456
    &torev=123457
    &format=json

### 26.4. Local Comparison

Local comparison should support review
of proposed changes without requiring
an additional MediaWiki request where
practical.

### 26.5. Source Preservation

Comparison operations should preserve
the original and modified content
required for user review.

### 26.6. Future Applications

Revision comparison may support:

- Edit conflict resolution.
- Recent changes review.
- Anti-vandalism functionality.
- Revision history investigation.
- User contribution review.
- Administrative investigation.

---

## 27. Administrative Operations

### 27.1. Overview

MediaWiki provides administrative
operations subject to applicable
user rights and site restrictions.

### 27.2. Administrative Capabilities

| Operation | General Responsibility |
|-----------|------------------------|
| Delete | Delete an applicable page. |
| Move | Rename or relocate an applicable page. |
| Protect | Modify page protection. |
| Undelete | Restore applicable deleted content. |
| Rollback | Revert applicable consecutive edits. |
| Block | Restrict an applicable user or address. |
| Unblock | Remove an applicable block. |
| Patrol | Mark applicable changes as reviewed. |

Not every operation is currently
implemented within Twain.

### 27.3. Delete

Delete operations may require:

- Page identity.
- Deletion reason.
- Applicable authorization token.
- User confirmation.
- Additional site-specific parameters.

Delete operations should require
appropriate confirmation.

### 27.4. Move

Move operations may require:

- Original page title.
- Destination title.
- Move reason.
- Associated talk page preference.
- Redirect creation preference.
- Applicable authorization token.

Suppressing redirect creation requires
the appropriate MediaWiki permission.

### 27.5. Protect

Protection operations may require:

- Page identity.
- Protection types.
- Protection levels.
- Expiration.
- Protection reason.
- Applicable authorization token.

Protection levels and available
protection types may vary by wiki.

### 27.6. Protection Expiration

Representative expiration choices
may include:

- Indefinite.
- One day.
- One week.
- One month.
- Six months.
- Custom expiration.

Expiration values must be translated
into parameters accepted by the
target MediaWiki installation.

### 27.7. Rollback

Rollback functionality requires
appropriate permissions and
operation-specific validation.

Rollback should remain distinguishable
from ordinary article editing and
user-directed undo operations.

### 27.8. Administrative Safety

Administrative operations should
account for:

- Correct target wiki.
- Correct page or user identity.
- Current authenticated session.
- Applicable permissions.
- Explicit operation intent.
- User confirmation.
- Operation-specific parameters.
- Confirmed server result.

### 27.9. Administrative Validation

Administrative functionality should
be validated using authorized accounts
and appropriate test environments.

Automated regression tests should
not perform destructive operations
against production wikis.

---

## 28. Wikidata and Wikibase Integration

### 28.1. Overview

Wikidata uses Wikibase infrastructure
to represent structured knowledge.

Wikibase functionality differs from
ordinary wikitext editing.

### 28.2. Entity Types

Representative Wikibase entity types
include:

- Items.
- Properties.
- Lexemes.
- Forms.
- Senses.
- MediaInfo entities.

Entity availability depends on the
applicable Wikibase installation.

### 28.3. Structured Information

Wikibase entities may contain:

- Labels.
- Descriptions.
- Aliases.
- Statements.
- Qualifiers.
- References.
- Sitelinks.
- Entity identifiers.

### 28.4. Representative API Modules

| API Module | General Responsibility |
|------------|------------------------|
| wbgetentities | Retrieve applicable entities. |
| wbsearchentities | Search applicable entities. |
| wbgetclaims | Retrieve applicable statements. |
| wbeditentity | Modify applicable entity information. |
| wbcreateclaim | Create applicable statements. |
| wbsetclaim | Modify applicable statements. |
| wbremoveclaims | Remove applicable statements. |

These modules represent potential
integration capabilities rather than
currently implemented Twain functionality.

### 28.5. Sitelink Analysis

Wikibase sitelinks may provide
information about corresponding pages
across associated wiki projects.

Potential applications include:

- Identifying related articles.
- Identifying missing sitelinks.
- Identifying existing Wikidata items.
- Cross-wiki maintenance analysis.
- User-facing informational alerts.

### 28.6. Read-only Integration

Initial Wikidata integration may
prioritize read-only functionality.

Read-only integration may provide
useful information without introducing
the complexity of structured entity
editing.

### 28.7. Structured Editing

Future structured editing would
require dedicated:

- Entity models.
- Statement models.
- Validation.
- Permission evaluation.
- Edit conflict handling.
- User interface functionality.
- Regression testing.

Wikitext-specific processing must
not be applied to Wikibase entity
content.

### 28.8. Wikidata Query Service

The Wikidata Query Service provides
SPARQL-based querying of applicable
Wikidata information.

Potential integration should account
for:

- Query complexity.
- Service usage requirements.
- Query timeouts.
- Result limits.
- Data freshness.
- Error handling.

### 28.9. Future Development

Wikidata and Wikibase integration
remain separate Twain development
workstreams.

---

## 29. Recent Changes and Anti-vandalism

### 29.1. Overview

MediaWiki provides information about
recent editing and administrative
activity.

This information may support future
Twain anti-vandalism and monitoring
capabilities.

### 29.2. Relevant API Modules

| Module | General Responsibility |
|--------|------------------------|
| recentchanges | Retrieve recent wiki changes. |
| usercontribs | Retrieve user contributions. |
| revisions | Retrieve revision information. |
| compare | Compare applicable revisions. |
| logevents | Retrieve administrative and other log events. |
| userinfo | Retrieve authenticated user information. |
| users | Retrieve applicable user information. |

### 29.3. EventStreams

Wikimedia provides EventStreams
infrastructure for applicable
real-time event information.

Potential integration may support:

- Recent change monitoring.
- Event filtering.
- Multi-wiki monitoring.
- Revision review.
- User-directed investigation.

EventStreams availability should not
be assumed for independent MediaWiki
installations.

### 29.4. Review Workflow

A future anti-vandalism workflow
may support:

1. Retrieve applicable recent changes.
2. Filter changes according to user
   preferences.
3. Retrieve relevant revision information.
4. Display revision differences.
5. Present available contextual information.
6. Allow user evaluation.
7. Present authorized corrective actions.
8. Confirm operation results.

### 29.5. Site-specific Policies

Vandalism identification, warning
procedures, reporting procedures,
and administrative escalation may
vary substantially between wikis.

Twain should not assume that English
Wikipedia procedures apply to every
MediaWiki installation.

### 29.6. Automated Classification

Future classification functionality
should distinguish between:

- Confirmed vandalism.
- Potential vandalism.
- Good-faith editing.
- Uncertain changes.
- Maintenance edits.
- Automated edits.
- Administrative operations.

Automated classification should not
be treated as conclusive evidence
of misconduct.

### 29.7. User-directed Actions

Potential corrective actions may
include:

- Reviewing changes.
- Undoing applicable edits.
- Performing authorized rollback.
- Providing applicable user warnings.
- Reporting through site-specific
  procedures.
- Performing authorized administrative
  actions.

Actions should respect applicable
permissions and site policies.

### 29.8. Future Development

Anti-vandalism functionality remains
a separate future development
workstream.

---

## 30. API Limits and Request Management

### 30.1. Overview

MediaWiki installations may impose
limits on API request frequency,
result sizes, and operation frequency.

### 30.2. Request Limits

Limits may depend on:

- API module.
- User rights.
- Authentication state.
- Server configuration.
- Request characteristics.
- Site usage policies.
- Current server load.

### 30.3. High API Limits

Some users may possess the
apihighlimits right.

Twain should not assume that all
authenticated users or bot accounts
possess increased API limits.

### 30.4. Request Batching

Batching may reduce unnecessary
network requests.

Potential applications include:

- Page existence verification.
- Redirect resolution.
- Page metadata retrieval.
- Title normalization.
- Applicable user information queries.

Batching should respect applicable
module-specific limits.

### 30.5. Maxlag

MediaWiki supports the maxlag
parameter for applicable API requests.

This parameter may help clients
avoid contributing unnecessary
load when database replication
lag exceeds an acceptable threshold.

Maxlag responses should be handled
according to applicable server
guidance.

### 30.6. Rate Limitation

Rate limitation responses should
be handled through controlled
request scheduling.

Applicable Retry-After information
should be respected where provided.

### 30.7. Request Scheduling

Future request scheduling may
support:

- Per-site request coordination.
- Controlled concurrency.
- Request prioritization.
- Cancellation.
- Rate limit handling.
- Retry scheduling.
- Diagnostic measurements.

### 30.8. User Configuration

Request frequency configuration
should remain consistent with
applicable site policies.

Application preferences should
not provide mechanisms intended
to circumvent server restrictions.

---

## 31. Retry and Recovery

### 31.1. Overview

Some MediaWiki communication failures
may be temporary.

Retry behavior should account for
the type of request and the nature
of the failure.

### 31.2. Retryable Conditions

Potential retryable conditions
include:

- Temporary connection failures.
- Temporary service unavailability.
- Applicable server overload.
- Applicable rate limitations.
- Expired authorization tokens.
- Explicitly retryable API responses.

### 31.3. Non-retryable Conditions

Conditions generally requiring
additional evaluation include:

- Invalid credentials.
- Permission rejection.
- Protected page rejection.
- Account blocks.
- Invalid request parameters.
- Unsupported operations.
- AbuseFilter rejection.
- Edit conflicts.
- CAPTCHA requirements.

### 31.4. Read-only Request Recovery

Read-only requests may generally
be retried when appropriate.

Retries should remain bounded and
cancellation-aware.

### 31.5. State-changing Request Recovery

State-changing operations require
additional care.

A network failure after request
submission does not independently
establish whether the server
completed the operation.

Before retrying an uncertain edit,
Twain should evaluate available
information concerning the current
page state and operation result.

### 31.6. Retry Backoff

Retry scheduling may use:

- Server-provided retry intervals.
- Exponential backoff.
- Bounded retry counts.
- Appropriate delay variation.
- Cancellation-aware delays.

### 31.7. Recovery Transparency

The application should provide
appropriate information when
an operation is:

- Retrying.
- Waiting for server availability.
- Waiting for rate limitation recovery.
- Requiring user interaction.
- Unable to confirm the result.

---

## 32. API Response Handling

### 32.1. Overview

MediaWiki responses should be
evaluated according to both HTTP
and API-level results.

### 32.2. Response Categories

Potential response categories
include:

- Successful result.
- Successful result with warnings.
- API error.
- Authentication requirement.
- CAPTCHA challenge.
- Continuation result.
- Incomplete result.
- Unexpected response.
- Invalid response format.

### 32.3. JSON Processing

JSON processing should account for:

- Missing properties.
- Optional properties.
- Unexpected property types.
- Additional properties.
- Empty collections.
- Different format versions.
- Extension-defined structures.

### 32.4. Structured Models

Structured response models may
improve:

- Type safety.
- Error classification.
- Testability.
- Maintainability.
- Documentation.
- Compatibility investigation.

### 32.5. Unknown Properties

Unknown response properties should
not automatically cause processing
failure when they do not affect
the required operation.

### 32.6. Required Properties

Missing required information should
produce an appropriate structured
failure rather than an assumed
successful result.

### 32.7. Historical XML Compatibility

Existing XML response processing
may remain necessary during
incremental modernization.

Migration toward JSON should
preserve equivalent functionality
and regression coverage.

---

## 33. Error Classification

### 33.1. Overview

MediaWiki errors should be classified
according to their operational
meaning.

### 33.2. Representative API Error Codes

| Error Code | General Meaning |
|------------|-----------------|
| badtoken | Invalid or expired authorization token. |
| assertuserfailed | Expected authenticated user assertion failed. |
| assertbotfailed | Expected bot assertion failed. |
| notloggedin | Authentication is required. |
| permissiondenied | Applicable permission is unavailable. |
| protectedpage | Page protection prevents the operation. |
| editconflict | Concurrent page changes prevent the edit. |
| blocked | Applicable user block prevents the operation. |
| maxlag | Server replication lag exceeds the requested threshold. |
| ratelimited | Applicable rate limit has been reached. |
| abusefilter-disallowed | AbuseFilter rejected the operation. |
| abusefilter-warning | AbuseFilter returned an applicable warning. |
| missingtitle | Requested page is unavailable as an existing page. |
| invalidtitle | Requested page title is invalid. |

Actual error codes and response
structures may vary by operation,
MediaWiki version, and installed
extensions.

### 33.3. HTTP Errors

Relevant HTTP response categories
include:

| Status | General Meaning |
|--------|-----------------|
| 200 | HTTP request completed successfully. |
| 400 | Invalid HTTP request. |
| 401 | Authentication required or unsuccessful. |
| 403 | Access forbidden. |
| 404 | Requested resource unavailable. |
| 429 | Request frequency limitation. |
| 500 | Internal server error. |
| 502 | Invalid upstream response. |
| 503 | Service temporarily unavailable. |
| 504 | Upstream request timeout. |

An HTTP 200 response may still
contain a MediaWiki API error.

### 33.4. Structured Error Information

Relevant error information may
include:

- Operation.
- Wiki identity.
- HTTP status.
- API error code.
- API error message.
- Retry eligibility.
- Authentication requirement.
- User interaction requirement.
- Diagnostic correlation information.

### 33.5. User-facing Error Messages

User-facing messages should provide
meaningful information concerning:

- What operation failed.
- Why the operation failed, if known.
- Whether article changes were preserved.
- Whether retrying is appropriate.
- Whether user interaction is required.

### 33.6. Unknown Errors

Unknown API errors should not
be silently ignored.

Relevant non-sensitive response
information should be retained
for appropriate diagnostic
investigation.

---

## 34. Asynchronous Processing and Cancellation

### 34.1. Overview

MediaWiki operations may require
significant execution time due
to network communication and
server processing.

Twain should continue modernizing
applicable API operations toward
Task-based asynchronous execution.

### 34.2. Cancellation Support

Cancellation is particularly
relevant to:

- Article retrieval.
- Article list generation.
- Redirect resolution.
- Page existence verification.
- Site configuration retrieval.
- Continued queries.
- Retry delays.
- Background analysis.

### 34.3. Cancellation Propagation

Cancellation tokens should be
propagated through applicable:

- Application services.
- API request methods.
- HTTP communication.
- Continued queries.
- Retry scheduling.
- Background operations.

### 34.4. Editing Cancellation

Cancellation of a submitted edit
requires careful interpretation.

Cancelling the local HTTP operation
does not independently establish
that the MediaWiki server cancelled
or rejected the edit.

Uncertain operation results should
be handled appropriately.

### 34.5. User Interface Responsiveness

Network communication should not
unnecessarily block the application
user interface.

Progress information and cancellation
controls should remain available
where practical.

### 34.6. Historical Background Requests

Remaining historical background
request and event-based processing
mechanisms should be evaluated
incrementally.

Migration should preserve existing
processing behavior.

Additional information is available in:

[DotNet.md](DotNet.md)

---

## 35. Caching

### 35.1. Overview

Caching may reduce unnecessary
MediaWiki requests and improve
application responsiveness.

### 35.2. Potential Cache Areas

Potential cache areas include:

- Site configuration.
- Namespace definitions.
- Interwiki mappings.
- Page existence.
- Redirect resolution.
- Template information.
- User information.
- Applicable page metadata.

### 35.3. Cache Identity

Cache entries should account for
the appropriate:

- Wiki identity.
- Page identity.
- User identity.
- Session identity.
- Request parameters.

Not every cache requires all
identity components.

### 35.4. Cache Freshness

Cached information may become
outdated.

Cache lifetime should reflect
the nature and operational
importance of the information.

### 35.5. Permission Caching

Cached user permissions should
not override current server-side
authorization decisions.

Permission information should
be refreshed when appropriate.

### 35.6. Cache Invalidation

Cache invalidation may be
necessary following:

- Site switching.
- Account switching.
- Authentication changes.
- Article editing.
- Page movement.
- Page deletion.
- Configuration changes.
- Cache expiration.

### 35.7. Negative Results

Confirmed missing pages may be
cached where appropriate.

Unconfirmed results and temporary
network failures should not be
treated as confirmed negative
results.

---

## 36. Security and Privacy

### 36.1. Overview

MediaWiki integration involves
authentication information,
external content, and potentially
sensitive application state.

### 36.2. Sensitive Information

Sensitive information may include:

- Passwords.
- Bot passwords.
- OAuth credentials.
- Authentication cookies.
- Session identifiers.
- Authorization tokens.
- CAPTCHA verification tokens.
- Private wiki content.
- Restricted revision information.

### 36.3. Credential Protection

Credentials should be stored using
appropriate protected storage.

Credentials should not be committed
to the source repository or
included in ordinary configuration
exports.

### 36.4. Diagnostic Redaction

Diagnostic information should
avoid exposing authentication
secrets or unnecessary private
content.

### 36.5. Session Isolation

Authenticated sessions should
remain isolated according to
their account and site context.

### 36.6. External Content

MediaWiki responses and rendered
content should be treated as
externally supplied information.

Application processing should
validate information according
to its intended purpose.

### 36.7. Restricted Information

Twain should respect restrictions
associated with:

- Deleted revisions.
- Suppressed revisions.
- Private wiki content.
- Restricted logs.
- Restricted user information.
- Administrative information.

### 36.8. Authorization

Client-side permission evaluation
provides application guidance.

MediaWiki server-side authorization
remains authoritative.

### 36.9. Security Boundaries

Twain must not provide mechanisms
intended to circumvent:

- Authentication requirements.
- CAPTCHA verification.
- Account blocks.
- Page protection.
- AbuseFilter rejection.
- Rate limits.
- Restricted content access.
- Site-specific authorization.

---

## 37. Diagnostics and Observability

### 37.1. Overview

MediaWiki communication diagnostics
may support troubleshooting,
compatibility investigation,
and performance analysis.

### 37.2. Potential Diagnostic Events

Potential events include:

- Authentication started.
- Authentication completed.
- Authentication failed.
- Site configuration retrieved.
- Article retrieval started.
- Article retrieval completed.
- Edit submitted.
- Edit confirmed.
- Edit rejected.
- Edit conflict detected.
- CAPTCHA challenge received.
- CAPTCHA verification cancelled.
- API continuation received.
- Rate limitation detected.
- Retry scheduled.
- Network operation cancelled.
- Unexpected response received.

### 37.3. Diagnostic Information

Relevant diagnostic information
may include:

- Timestamp.
- Operation name.
- Wiki identity.
- Request duration.
- HTTP status.
- API result classification.
- Retry count.
- Result count.
- Cancellation state.
- Application version.
- Correlation identifier.

### 37.4. Request Logging

Request logging should avoid
unnecessary recording of:

- Authentication credentials.
- Session cookies.
- Authorization tokens.
- CAPTCHA responses.
- Complete private article content.
- Sensitive request parameters.

### 37.5. Response Logging

Complete API response logging
should not be enabled indiscriminately.

Structured summaries should generally
be preferred where sufficient for
the investigation.

### 37.6. User-configurable Diagnostics

Future diagnostic preferences may
allow users to control applicable:

- API operation logging.
- Error logging.
- Performance measurements.
- Processing event logging.
- Notification logging.

Diagnostic infrastructure remains
a separate development workstream.

---

## 38. Performance and Resource Management

### 38.1. Overview

MediaWiki communication performance
depends on both local application
behavior and external service
conditions.

### 38.2. Performance Areas

Relevant performance areas include:

- Authentication duration.
- Site configuration retrieval.
- Article retrieval.
- Article saving.
- List generation.
- Redirect resolution.
- Page existence verification.
- Template information retrieval.
- Preview generation.
- Revision comparison.
- API response parsing.

### 38.3. Performance Measurements

| Measurement | Purpose |
|-------------|---------|
| Request Duration | Measure individual request latency. |
| Request Count | Identify unnecessary API communication. |
| Response Size | Measure transferred response volume. |
| Result Count | Evaluate query efficiency. |
| Cache Hit Rate | Evaluate cache effectiveness. |
| Retry Count | Identify communication instability. |
| Continuation Count | Evaluate multi-request query behavior. |
| Parsing Duration | Measure local response processing. |
| Cancellation Duration | Measure operation responsiveness to cancellation. |

### 38.4. Network and Local Processing

Performance investigation should
distinguish between:

- Network latency.
- Server processing time.
- Local response parsing.
- Local article processing.
- User interface synchronization.
- Cache management.

### 38.5. Request Reduction

Potential request reduction
opportunities include:

- Appropriate batching.
- Appropriate caching.
- Retrieving only required properties.
- Reusing applicable site information.
- Avoiding duplicate queries.
- Combining compatible query operations.

### 38.6. Parallel Requests

Parallel requests should be
introduced only where appropriate.

Relevant considerations include:

- API usage requirements.
- Server load.
- Request ordering.
- Session isolation.
- Shared state.
- Rate limits.
- Cancellation.
- Resource consumption.

### 38.7. Performance Workstream

Detailed performance investigation
remains a separate Twain development
workstream.

API optimization should be guided
by reproducible measurements rather
than assumptions.

---

## 39. Automated Regression Testing

### 39.1. Overview

MediaWiki API regression testing
should validate request construction,
response interpretation, and
application behavior.

Twain uses NUnit for applicable
automated regression testing.

### 39.2. Request Construction

Relevant coverage includes:

- API endpoint construction.
- Request parameter encoding.
- Authentication parameters.
- Token parameters.
- Edit parameters.
- CAPTCHA response parameters.
- Continuation parameters.
- Administrative operation parameters.

### 39.3. Response Processing

Relevant coverage includes:

- Successful responses.
- API errors.
- HTTP errors.
- Missing properties.
- Optional properties.
- Unexpected properties.
- Invalid response formats.
- JSON format differences.
- Extension-defined responses.

### 39.4. Authentication Testing

Relevant coverage includes:

- Authentication result classification.
- Session isolation.
- Token management.
- Authentication expiration.
- Permission evaluation.
- Account switching.
- Site switching.

### 39.5. Editing Testing

Relevant coverage includes:

- Successful edit handling.
- No-change handling.
- Edit conflict handling.
- Pending edit preservation.
- CAPTCHA handling.
- AbuseFilter handling.
- Invalid token handling.
- Uncertain operation results.
- Cancellation.

### 39.6. List Provider Testing

Relevant coverage includes:

- Request construction.
- Continuation handling.
- Result limits.
- Duplicate handling.
- Partial results.
- Cancellation.
- Provider registration.
- Error handling.

### 39.7. Redirect Testing

Relevant coverage includes:

- Direct redirects.
- Redirect chains.
- Section fragments.
- Missing destinations.
- Invalid titles.
- Title normalization.
- Language conversion.
- Interwiki destinations.
- Unconfirmed destinations.

### 39.8. Administrative Testing

Relevant coverage includes:

- Operation parameter construction.
- Permission evaluation.
- Confirmation requirements.
- Operation result classification.
- Cancellation.
- Error handling.

### 39.9. Test Fixtures

Controlled API response fixtures
should be preferred for deterministic
automated regression tests.

Fixtures should not contain live
credentials, authentication tokens,
or unnecessary private content.

### 39.10. External Integration Tests

External integration tests should
remain distinguishable from ordinary
unit tests.

They may require:

- Network availability.
- A designated test wiki.
- Authorized test credentials.
- Specific extensions.
- Specific site configuration.
- Controlled test pages.

### 39.11. Production Safety

Automated tests should not
unintentionally perform state-changing
operations against production wikis.

Additional information is available in:

[NUnit.md](NUnit.md)

---

## 40. Compatibility Testing

### 40.1. Overview

MediaWiki compatibility should be
evaluated across representative
environments.

### 40.2. Compatibility Dimensions

| Dimension | Representative Variations |
|-----------|---------------------------|
| Hosting | Wikimedia, Miraheze, Fandom, independent. |
| MediaWiki Version | Different supported installations. |
| Authentication | Anonymous, standard login, bot passwords, additional mechanisms. |
| Permissions | Ordinary user, bot, administrator, restricted account. |
| Language | English, other Latin scripts, non-Latin scripts. |
| Namespace | Standard and custom namespaces. |
| CAPTCHA | Different providers and configurations. |
| Content Model | Wikitext, JSON, Lua, Wikibase, others. |
| Endpoint | Standard and custom script paths. |
| Network | Normal connectivity, timeout, interruption, rate limitation. |

### 40.3. Representative Functional Validation

Compatibility testing should evaluate
applicable:

- Authentication.
- Site configuration.
- Namespace discovery.
- Article retrieval.
- Article editing.
- List generation.
- Redirect resolution.
- CAPTCHA handling.
- Administrative operations.
- Session switching.
- Cancellation.
- Error handling.

### 40.4. Authorized Test Environments

State-changing compatibility testing
should use authorized accounts and
appropriate test pages or installations.

### 40.5. Compatibility Records

Future compatibility records may
include:

- Wiki environment.
- MediaWiki version.
- Relevant extensions.
- Tested feature.
- Twain version.
- Test result.
- Known limitations.
- Validation date.

### 40.6. Compatibility Limitations

Successful validation against one
MediaWiki installation does not
independently establish compatibility
with all installations.

---

## 41. API Change Management

### 41.1. Overview

MediaWiki APIs may change as
MediaWiki and its extensions
continue development.

### 41.2. Change Sources

Relevant changes may include:

- MediaWiki version upgrades.
- API module changes.
- Parameter changes.
- Response format changes.
- Authentication changes.
- Permission changes.
- Extension changes.
- Site configuration changes.
- Security requirements.
- API usage policy changes.

### 41.3. Change Investigation

When an API compatibility issue
is identified:

1. Identify the affected operation.
2. Identify the target installation.
3. Record the applicable MediaWiki
   version where available.
4. Identify relevant extensions.
5. Review the actual API response.
6. Review applicable documentation.
7. Establish a reproducible test.
8. Determine the compatibility impact.
9. Implement an appropriate correction.
10. Validate existing functionality.
11. Update relevant documentation.

### 41.4. Backward Compatibility

API changes should account for
existing supported MediaWiki
installations.

New API capabilities should not
unnecessarily eliminate compatibility
with older installations.

### 41.5. Capability Detection

Capability detection should be
preferred over unnecessary
hard-coded version assumptions
where practical.

### 41.6. Historical Defect Tracking

Relevant historical AutoWikiBrowser
Phabricator tickets may provide
useful information concerning:

- API compatibility.
- Authentication.
- Article editing.
- List providers.
- Redirect handling.
- Error handling.
- MediaWiki version changes.

Historical defects should be
evaluated for their applicability
to Twain before implementation.

### 41.7. Issue Traceability

Relevant corrections should retain
appropriate references to:

- Twain issue identifiers.
- Historical Phabricator tickets.
- MediaWiki documentation.
- Extension documentation.
- Regression tests.
- Relevant upstream changes.

---

## 42. Validation Checklists

### 42.1. API Communication

- [ ] Correct wiki endpoint is selected.
- [ ] Request parameters are correctly encoded.
- [ ] Appropriate HTTP method is used.
- [ ] Application identification is present.
- [ ] HTTPS is used where supported.
- [ ] Cancellation is propagated.
- [ ] HTTP results are evaluated.
- [ ] API results are evaluated.
- [ ] Sensitive information is protected.

### 42.2. Authentication

- [ ] Correct account identity is selected.
- [ ] Correct wiki identity is selected.
- [ ] Authentication result is verified.
- [ ] Session information is isolated.
- [ ] User permissions are retrieved.
- [ ] Applicable restrictions are evaluated.
- [ ] Authentication tokens are protected.
- [ ] Logout clears appropriate session state.

### 42.3. Article Editing

- [ ] Correct article identity is established.
- [ ] Original revision information is retained.
- [ ] Content model is supported.
- [ ] Proposed changes are preserved.
- [ ] Edit summary is retained.
- [ ] Applicable permissions are evaluated.
- [ ] Edit conflict information is submitted.
- [ ] CAPTCHA requirements are handled.
- [ ] API result is confirmed.
- [ ] Editing statistics reflect the actual result.

### 42.4. CAPTCHA

- [ ] Challenge is correctly recognized.
- [ ] Provider is correctly identified.
- [ ] Pending edit is preserved.
- [ ] Challenge information is presented.
- [ ] User response is correctly associated.
- [ ] Provider-specific parameters are correct.
- [ ] Incorrect responses are handled.
- [ ] Expired challenges are handled.
- [ ] Cancellation is supported.
- [ ] Unsupported providers are handled safely.
- [ ] Successful verification does not
      duplicate the original edit.

### 42.5. List Generation

- [ ] Correct provider is selected.
- [ ] Provider parameters are validated.
- [ ] Namespace requirements are respected.
- [ ] Continuation is handled.
- [ ] Result limits are respected.
- [ ] Duplicate behavior is appropriate.
- [ ] Cancellation is supported.
- [ ] Partial results are identified.
- [ ] API errors are handled.

### 42.6. Administrative Operations

- [ ] Correct wiki is selected.
- [ ] Correct target is identified.
- [ ] Applicable permissions are evaluated.
- [ ] Operation parameters are validated.
- [ ] User confirmation is obtained.
- [ ] Authorization token is appropriate.
- [ ] Server result is confirmed.
- [ ] Failure information is presented.

### 42.7. Compatibility

- [ ] Site configuration is discovered.
- [ ] Custom script paths are supported.
- [ ] Namespace configuration is respected.
- [ ] Content models are evaluated.
- [ ] Site-specific permissions are respected.
- [ ] Extension-specific responses are handled.
- [ ] Wiki language requirements are considered.
- [ ] Unsupported functionality is identified.

---

## 43. Troubleshooting

| Symptom | Potential Cause | Recommended Investigation |
|---------|-----------------|---------------------------|
| Wiki cannot be connected. | Invalid endpoint or unavailable server. | Verify API endpoint and script path. |
| Login fails. | Invalid credentials or unsupported authentication. | Review authentication response and site requirements. |
| Login succeeds but editing fails. | Missing rights or site restrictions. | Retrieve current user information and evaluate API error. |
| Account permissions appear incorrect. | Cached or cross-site permission information. | Refresh site-specific permissions and verify session isolation. |
| Article cannot be retrieved. | Invalid title, missing page, or restricted access. | Review page identity and API response. |
| Article content is empty. | Unsupported response structure or content model. | Review revision slots and response parsing. |
| Article cannot be saved. | Permission, token, conflict, or extension restriction. | Review structured edit response. |
| Edit result is uncertain. | Connection interrupted after submission. | Verify current revision state before retrying. |
| CAPTCHA is not displayed. | Unsupported challenge or incorrect response parsing. | Review challenge model and provider identification. |
| CAPTCHA response is rejected. | Incorrect parameters, expired challenge, or invalid response. | Review provider requirements and pending challenge state. |
| Pending edit disappears. | Incorrect challenge or session state handling. | Review pending edit preservation. |
| hCaptcha cannot initialize. | Provider integration or browser configuration requirement. | Review officially supported integration requirements. |
| AbuseFilter warning repeats. | Warning acknowledgement or edit state issue. | Review server response and permitted resubmission behavior. |
| List generation stops early. | Continuation, result limit, or network failure. | Review continuation values and result completeness. |
| List generation cannot be stopped. | Missing cancellation propagation. | Review provider and HTTP operation cancellation. |
| Redirect resolves incorrectly. | Title normalization or redirect chain handling. | Review complete resolution information. |
| Existing page appears as a redlink. | Unconfirmed result treated as missing. | Review page existence classification. |
| Preview differs from the wiki. | Incorrect page context or rendering configuration. | Review parse parameters and target site. |
| Administrative operation fails. | Missing permission or invalid parameters. | Review rights and operation-specific response. |
| API requests are unusually slow. | Network latency, server load, or excessive requests. | Collect request-specific measurements. |
| Requests receive HTTP 429. | Rate limitation. | Respect server guidance and review request scheduling. |
| API returns maxlag. | Server replication lag. | Apply controlled retry behavior. |
| One wiki works but another does not. | Site configuration or extension differences. | Compare capabilities and authentication requirements. |
| Application receives HTTP 200 but operation fails. | MediaWiki API-level error. | Evaluate the structured API response. |

---

## 44. Known Limitations and Considerations

Current MediaWiki integration
considerations include:

- MediaWiki installations vary substantially
  in configuration and capabilities.
- Not every API module is implemented
  within Twain.
- Historical API infrastructure remains
  subject to incremental modernization.
- Some networking operations may retain
  synchronous compatibility boundaries.
- Authentication mechanisms vary between
  installations.
- Global account-centric profile management
  remains under development.
- User rights must be evaluated separately
  for each wiki.
- CAPTCHA provider compatibility remains
  incomplete.
- hCaptcha end-to-end integration requires
  additional verification.
- Administrative operations require further
  authorized functional validation.
- API continuation handling requires
  ongoing provider-specific validation.
- Content models other than wikitext
  require dedicated processing.
- Wikidata integration remains a future
  development area.
- Anti-vandalism functionality remains
  a future development area.
- API performance requires measured
  investigation.
- External service availability cannot
  be guaranteed.
- Server-side restrictions remain
  authoritative.

These considerations should be
reviewed as Twain continues its
development.

---

## 45. Future Improvements

The following improvements may
be considered during future
development cycles.

### 45.1. API Architecture

| ID | Improvement |
|----|-------------|
| API-01 | Review existing API component responsibilities. |
| API-02 | Establish consistent request construction infrastructure. |
| API-03 | Expand structured API response models. |
| API-04 | Improve separation of transport and application logic. |
| API-05 | Improve API capability discovery. |
| API-06 | Continue migration from legacy networking infrastructure. |
| API-07 | Review remaining XML response processing. |
| API-08 | Evaluate additional REST API integration opportunities. |

### 45.2. Authentication and Profiles

| ID | Improvement |
|----|-------------|
| API-09 | Improve authenticated session isolation. |
| API-10 | Improve token lifetime management. |
| API-11 | Improve authentication error classification. |
| API-12 | Evaluate additional authentication mechanisms. |
| API-13 | Support global account-centric profile configuration. |
| API-14 | Improve site-specific permission evaluation. |
| API-15 | Improve block and restriction handling. |
| API-16 | Improve session expiration recovery. |

### 45.3. Editing

| ID | Improvement |
|----|-------------|
| API-17 | Improve structured edit result handling. |
| API-18 | Improve edit conflict recovery. |
| API-19 | Improve uncertain edit result verification. |
| API-20 | Improve content model validation. |
| API-21 | Review edit tag support. |
| API-22 | Improve AbuseFilter warning handling. |
| API-23 | Improve spam filter error handling. |
| API-24 | Improve operation-specific retry behavior. |

### 45.4. CAPTCHA

| ID | Improvement |
|----|-------------|
| API-25 | Complete FancyCaptcha compatibility validation. |
| API-26 | Evaluate SimpleCaptcha compatibility. |
| API-27 | Complete QuestyCaptcha support. |
| API-28 | Complete supported hCaptcha integration. |
| API-29 | Evaluate Turnstile integration. |
| API-30 | Improve provider-specific challenge models. |
| API-31 | Improve CAPTCHA expiration handling. |
| API-32 | Expand CAPTCHA regression coverage. |

### 45.5. List Providers and Analysis

| ID | Improvement |
|----|-------------|
| API-33 | Improve shared continuation handling. |
| API-34 | Expand available list providers. |
| API-35 | Improve recursive list generation. |
| API-36 | Improve partial result handling. |
| API-37 | Expand redirect resolution capabilities. |
| API-38 | Improve page existence verification. |
| API-39 | Improve API-assisted wikilink analysis. |
| API-40 | Improve site-specific configuration discovery. |

### 45.6. Administrative Functionality

| ID | Improvement |
|----|-------------|
| API-41 | Complete authorized delete operation validation. |
| API-42 | Complete authorized move operation validation. |
| API-43 | Complete authorized protect operation validation. |
| API-44 | Evaluate rollback integration. |
| API-45 | Evaluate patrol integration. |
| API-46 | Evaluate additional administrative operations. |

### 45.7. Expanded MediaWiki Capabilities

| ID | Improvement |
|----|-------------|
| API-47 | Evaluate read-only Wikidata integration. |
| API-48 | Evaluate Wikibase entity models. |
| API-49 | Evaluate Wikidata sitelink analysis. |
| API-50 | Evaluate Wikidata Query Service integration. |
| API-51 | Evaluate recent changes monitoring. |
| API-52 | Evaluate Wikimedia EventStreams integration. |
| API-53 | Expand revision comparison capabilities. |
| API-54 | Establish anti-vandalism API foundations. |

### 45.8. Reliability and Performance

| ID | Improvement |
|----|-------------|
| API-55 | Improve API request cancellation coverage. |
| API-56 | Improve request scheduling. |
| API-57 | Improve rate limitation handling. |
| API-58 | Improve maxlag handling. |
| API-59 | Review HTTP client lifetime management. |
| API-60 | Improve API request batching. |
| API-61 | Improve cache identity and invalidation. |
| API-62 | Establish API performance measurements. |
| API-63 | Improve structured API diagnostics. |
| API-64 | Expand API compatibility regression testing. |

### 45.9. Development Scope

These identifiers are local documentation
references.

They do not replace Twain's formal
development task register.

Implementation remains subject to:

- Technical evaluation.
- Development priorities.
- Existing application requirements.
- MediaWiki compatibility.
- Site-specific restrictions.
- Security requirements.
- Regression testing.
- Demonstrated application benefits.

The following related areas remain
separate development workstreams:

- CAPTCHA modernization.
- Profiles and global accounts.
- Registry and legacy profile migration.
- List provider modernization.
- Wikilink analysis.
- Redirect resolution.
- Reference processing modernization.
- General Fixes modernization.
- Tagger modernization.
- Administrative functionality.
- Wikidata integration.
- Anti-vandalism functionality.
- Historical AutoWikiBrowser defect review.
- Performance investigation.
- Application diagnostics.
- Cross-platform target framework migration.
- Legacy plugin architecture modernization.
- Remaining AWB compatibility identifiers.
- Published application size optimization.

---

## 46. Related Documentation

### 46.1. Twain Project Documentation

Related project documentation includes:

- Project Terminology.
- Migration Strategy.
- Solution Inventory.
- Solution Architecture.
- Dependency Audit.
- Code Health Assessment.
- Migration Assessment.
- Developer and Contributor Guide.
- MediaWiki Compatibility and Limitations.
- Troubleshooting and Diagnostics Guide.
- Custom Module Development Guide.
- Historical AutoWikiBrowser Documentation.

### 46.2. Twain Development Documentation

- [Monaco Editor](Monaco.md)
- [Roslyn](Roslyn.md)
- [Avalonia](Avalonia.md)
- [NUnit](NUnit.md)
- [Velopack](Velopack.md)
- [Nerdbank.GitVersioning](Nerdbank.GitVersioning.md)
- [WebView2](WebView2.md)
- [GitHub Actions](GitHubActions.md)
- [.NET](DotNet.md)

### 46.3. General MediaWiki Documentation

- [MediaWiki](https://www.mediawiki.org/)
- [Action API](https://www.mediawiki.org/wiki/API:Main_page)
- [REST API](https://www.mediawiki.org/wiki/API:REST_API)
- [API Etiquette](https://www.mediawiki.org/wiki/API:Etiquette)
- [API Data Formats](https://www.mediawiki.org/wiki/API:Data_formats)
- [API Errors and Warnings](https://www.mediawiki.org/wiki/API:Errors_and_warnings)
- [API Continuation](https://www.mediawiki.org/wiki/API:Continue)
- [API Maxlag](https://www.mediawiki.org/wiki/API:Maxlag_parameter)
- [API Parameter Information](https://www.mediawiki.org/wiki/API:Parameter_information)

### 46.4. Authentication and Permissions

- [API Login](https://www.mediawiki.org/wiki/API:Login)
- [API ClientLogin](https://www.mediawiki.org/wiki/API:Clientlogin)
- [API Tokens](https://www.mediawiki.org/wiki/API:Tokens)
- [API User Information](https://www.mediawiki.org/wiki/API:Userinfo)
- [Bot Passwords](https://www.mediawiki.org/wiki/Manual:Bot_passwords)
- [OAuth Extension](https://www.mediawiki.org/wiki/Extension:OAuth)
- [CentralAuth Extension](https://www.mediawiki.org/wiki/Extension:CentralAuth)
- [User Rights](https://www.mediawiki.org/wiki/Manual:User_rights)

### 46.5. Article Editing and Retrieval

- [API Edit](https://www.mediawiki.org/wiki/API:Edit)
- [API Revisions](https://www.mediawiki.org/wiki/API:Revisions)
- [API Query](https://www.mediawiki.org/wiki/API:Query)
- [API Parse](https://www.mediawiki.org/wiki/API:Parsing_wikitext)
- [API Compare](https://www.mediawiki.org/wiki/API:Compare)
- [API Expandtemplates](https://www.mediawiki.org/wiki/API:Expandtemplates)
- [API Siteinfo](https://www.mediawiki.org/wiki/API:Siteinfo)

### 46.6. CAPTCHA and Anti-abuse

- [ConfirmEdit Extension](https://www.mediawiki.org/wiki/Extension:ConfirmEdit)
- [Wikimedia hCaptcha Integration](https://www.mediawiki.org/wiki/Product_Safety_and_Integrity/hCaptcha)
- [hCaptcha Documentation](https://docs.hcaptcha.com/)
- [Cloudflare Turnstile Documentation](https://developers.cloudflare.com/turnstile/)
- [AbuseFilter Extension](https://www.mediawiki.org/wiki/Extension:AbuseFilter)
- [SpamBlacklist Extension](https://www.mediawiki.org/wiki/Extension:SpamBlacklist)

### 46.7. Administrative Operations

- [API Delete](https://www.mediawiki.org/wiki/API:Delete)
- [API Move](https://www.mediawiki.org/wiki/API:Move)
- [API Protect](https://www.mediawiki.org/wiki/API:Protect)
- [API Rollback](https://www.mediawiki.org/wiki/API:Rollback)
- [API Patrol](https://www.mediawiki.org/wiki/API:Patrol)
- [API Block](https://www.mediawiki.org/wiki/API:Block)

### 46.8. Expanded Integration

- [API Recent Changes](https://www.mediawiki.org/wiki/API:Recentchanges)
- [Wikimedia EventStreams](https://www.mediawiki.org/wiki/EventStreams)
- [Wikibase API](https://www.mediawiki.org/wiki/Wikibase/API)
- [Wikidata](https://www.wikidata.org/)
- [Wikidata Query Service](https://query.wikidata.org/)
- [Wikimedia API Usage Guidelines](https://foundation.wikimedia.org/wiki/Policy:Wikimedia_Foundation_API_Usage_Guidelines)
- [Wikimedia Phabricator](https://phabricator.wikimedia.org/)

---

## 47. Document Maintenance

This document should be reviewed
whenever changes materially affect
Twain's MediaWiki integration.

Relevant changes include:

- MediaWiki API modernization.
- Authentication changes.
- Profile architecture changes.
- Global account integration.
- Session management changes.
- Permission evaluation changes.
- Site configuration changes.
- Article retrieval changes.
- Article editing changes.
- CAPTCHA provider support.
- AbuseFilter handling.
- List provider changes.
- Redirect resolution changes.
- Wikilink analysis changes.
- Administrative functionality.
- Wikidata integration.
- Anti-vandalism functionality.
- Network communication changes.
- API response processing changes.
- Error handling changes.
- Diagnostic infrastructure changes.
- Performance improvements.
- MediaWiki compatibility changes.
- Security requirements.

Documentation should distinguish
implemented functionality from
proposed functionality.

Compatibility claims should be
supported by appropriate validation.

The repository source code, automated
tests, and applicable upstream API
documentation remain authoritative
for implementation and protocol
requirements.

Historical information should be
retained where it provides useful
migration, compatibility, troubleshooting,
or architectural context.

### 47.1. Maintenance History

| Date | Twain Version | Description |
|------|---------------|-------------|
| 2027-01-01 | 3.0.8 Development | Initial MediaWiki API development documentation covering communication architecture, authentication, permissions, editing, CAPTCHA, list providers, redirects, administrative operations, Wikidata, anti-vandalism, security, diagnostics, compatibility, and future development opportunities. |
