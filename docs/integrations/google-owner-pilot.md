# Owner pilot for Google Calendar and Gmail

This guide uses synthetic accounts and placeholder values. Never commit OAuth secrets, real account details, message contents or private event data.

## 1. Prepare test accounts and consent

1. Choose an adult test member of the household and Google accounts containing only synthetic calendar events and email threads.
2. In Google Cloud, create or select a project controlled by the pilot owner. Enable Google Calendar API and the Gmail MCP API. Configure the OAuth consent screen for the intended test audience and add the synthetic accounts as test users when the app is in testing mode.
3. Create a separate OAuth web client for Calendar and Gmail. Keep each client ID and secret in the private deployment environment. Do not paste credentials into this guide, an issue, a pull request or chat.
4. Review the requested scopes on each consent screen. Calendar must be read-only. Gmail must use the documented read-only MCP scopes. Decline the flow if Google displays broader access than expected.

## 2. Register callback URLs

Register the exact HTTPS callback URLs below as authorized redirect URIs on their corresponding Google OAuth web clients:

- Calendar: `https://<domusmind-host>/settings/oauth/google-calendar/callback`
- Gmail: `https://<domusmind-host>/settings/oauth/gmail/callback`

Replace `<domusmind-host>` with the HTTPS host used by the pilot. The scheme, host, path and any port must match the deployed configuration exactly. Do not use a wildcard or a production account callback for a test deployment.

## 3. Configure the private deployment

Set these variables in the private Compose `.env` used by the core service:

```dotenv
GOOGLE_CALENDAR_CLIENT_ID=<calendar-web-client-id>
GOOGLE_CALENDAR_CLIENT_SECRET=<calendar-web-client-secret>
GOOGLE_CALENDAR_REDIRECT_URI=https://<domusmind-host>/settings/oauth/google-calendar/callback
GMAIL_CLIENT_ID=<gmail-web-client-id>
GMAIL_CLIENT_SECRET=<gmail-web-client-secret>
GMAIL_REDIRECT_URI=https://<domusmind-host>/settings/oauth/gmail/callback
```

Keep the existing ASP.NET Core Data Protection key store stable across restarts. Restart the core service after changing credentials. Confirm that the Calendar and Gmail connection controls are available in the signed-in adult's Account settings.

## 4. Test Google Calendar

1. Sign in as the adult test member and open **Account → Calendars**.
2. Connect the synthetic Calendar account and approve the read-only request.
3. Select one calendar containing synthetic events. Verify the event appears in the personal Agenda, including an all-day event that spans two dates and a timed event crossing midnight in the household time zone.
4. Verify the selected calendar starts shared with the household using a second synthetic adult account. Restrict it to personal-only visibility and confirm it disappears for the other member. Reconfigure the selection and confirm that the audience choice is retained.
5. Ask the Telegram household assistant and the MCP member-Agenda tool for the same dates. Confirm that neither response nor its context contains the Google events or Google refresh status. Outlook entries should keep their existing behavior.
6. Disconnect the account and confirm that its entries and connection disappear from the web Agenda.

## 5. Test Gmail

1. In **My account → Gmail**, connect one synthetic Gmail account and approve the displayed read-only request.
2. Connect a second synthetic account. Confirm that each connection is listed independently and can be disconnected independently.
3. Open the dedicated private chat for the Mail personal agent. Ask a question whose answer is present in the synthetic threads from both accounts.
4. Confirm the answer identifies mailbox coverage and links to the source threads. Check that attachment contents are excluded and that the configured local model handles the mailbox text.
5. Disconnect one account and repeat the query. Confirm the disconnected mailbox is no longer read and the remaining account still works.

## 6. Record results safely

Record pass/fail, the application version, and non-sensitive error categories only. Do not attach tokens, client secrets, email addresses, event titles, message bodies, screenshots containing personal data or raw provider responses. Revoke the test grants in the Google account after the pilot.

## Scope and known qualification

This pilot guide exercises the current implementation. Google Calendar REST import supports the web Agenda only. Google events and refresh status are excluded from MCP and Telegram agent context. Gmail uses Google's Gmail MCP. Any future Google Calendar agent access must use the official Google Calendar MCP and receive a separate product decision. This guide does not qualify Calendar agent access or establish an exception to Google's terms.
