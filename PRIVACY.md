# TankArena prototype privacy information

This describes the current prototype, reviewed on 2026-10-03. It is not a statement about future releases or independently operated servers.

## On your computer

The game saves display, audio, mouse sensitivity and guide preferences in `player_settings.json`, and addresses you choose to save in `saved_servers.json`. On Windows these normally live in `%APPDATA%\Godot\app_userdata\TankArena`. Engine logs also live under the game's user-data folder unless a launcher chooses another log location. Dedicated-server settings and optional operator command files live at paths chosen by the operator.

Logs can include server addresses/ports, peer identifiers, match/operator status, player names, local paths, graphics hardware and error diagnostics. The application does not upload these logs automatically. Delete local saved files/logs after closing the game to remove them; deleting settings resets preferences and saved addresses. Removing the game folder alone may leave user data behind. Developer test logs are retained separately until the developer removes them.

## When you join or host

Joining sends your network address to the server and sends your chosen player name, controls and match activity needed to run the game. Other players receive names, scores, tank movement, shots and match state. The server operator can observe participants and retain logs; ask that operator about their retention and use. Avoid putting personal information in a player name.

The prototype connection is not encrypted and does not verify a server's identity through an account or certificate. Use trusted hosts and networks. Hosting for your network listens for incoming connections; local-only hosting is available for testing. The hosting screen lists usable local addresses. Copying an invitation changes the clipboard only when you select Copy; an invitation contains an address and port, not a secret access token. Be deliberate about where you share it.

The reviewed game code contains no analytics service, advertising, account service, automatic updater, microphone/voice capture or automatic diagnostic upload. Development tools, the operating system and independent server operators have their own behavior and policies.

## Sharing diagnostics

Review and redact names, addresses, local paths and any private configuration before sharing logs or screenshots. Use the private reporting instructions in [SECURITY.md](SECURITY.md) for suspected vulnerabilities. Public distribution requires review of this information and a verified owner contact route first.
