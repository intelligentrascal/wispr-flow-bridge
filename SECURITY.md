# Security Policy

## Reporting a vulnerability

If you find a security vulnerability in Wispr Flow Bridge, please **do not open a public issue**.

Email the maintainers privately at the address listed on the GitHub profile, or use GitHub's [private vulnerability reporting](https://github.com/intelligentrascal/wispr-flow-bridge/security/advisories/new) feature.

Please include:

- A description of the vulnerability and its impact
- Steps to reproduce
- Affected versions

You should receive a response within 7 days. Please do not disclose the issue publicly until it has been addressed.

## Security posture

- This application is **fully local** — it makes no network calls and collects no telemetry.
- It reads only clipboard ownership metadata and foreground-window identity. It does **not** read or store clipboard content.
- No secrets, tokens, or credentials are ever stored, logged, or transmitted.
- The attack surface is deliberately small: a clipboard listener, a foreground-window check, and `SendInput` keystroke synthesis.

## Reporting non-security bugs

Please use [GitHub Issues](https://github.com/intelligentrascal/wispr-flow-bridge/issues) for non-security bugs and feature requests.
