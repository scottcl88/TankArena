# TankArena security reporting

TankArena is a private prototype. Only the current source checkpoint is maintained; older private packages may lack fixes. Local tests do not establish safety for internet hosting.

Send suspected vulnerabilities to the owner-designated contact: **Niche Cloud, LLC**, [nichecloud.io](https://nichecloud.io), **support@nichecloud.io**. The owner designated this address for reports; delivery and monitoring have not been independently tested, and no response-time guarantee is established. If using an issue in this private repository, first confirm it remains private and that all collaborators may see the report. Do not post exploits, credentials, personal data or private logs in a public issue.

Include the source revision or package version, operating system, affected host/client role, concise reproduction steps, expected and observed behavior, and redacted evidence. Test only systems you own or have permission to test. The owner will assess severity, reproduction, remediation and any needed disclosure; no response-time guarantee is established.

Before public source or build distribution, verify mailbox delivery and monitoring, identify supported releases, and review the reporting process. GitHub private vulnerability reporting must be configured and tested if selected; it is not currently enabled/verified for this private repository.

See [security review](docs/SECURITY_REVIEW.md) and [release checklist](docs/RELEASE_CHECKLIST.md) for current findings and release gates.

The [broader native review](docs/BROAD_NATIVE_REVIEW.md) records findings in the historical private.5 engine. The [M10 candidate review](docs/M10_CLOSEOUT.md) records isolated corrections and current release holds. Current gameplay accepts no peer-provided SVGs. Public distribution, internet servers and new untrusted-content features remain held. The owner-designated contact is documented above. Delivery is verified (2026-12-03): `nichecloud.io` MX records route to Zoho Mail (`mx.zoho.com`/`mx2`/`mx3`), SPF includes Zoho, SES DKIM for `nichecloud.io` reports SUCCESS, and a live end-to-end test email to `support@nichecloud.io` was delivered and confirmed. Monitoring is in place: DMARC aggregate/forensic reports route to `scott.lewis@nichecloud.io`, and SES bounce/complaint events feed a Firestore suppression/events pipeline.
