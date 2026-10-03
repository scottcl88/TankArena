TankArena - private prototype

Open TankArena.exe. Keep every file and subfolder beside it together.
Play Solo starts practice with bots. Host a Match starts a match and lets
you play in the same window. Join a Match accepts an address from a host.
Other players need a matching build; no public matchmaking is provided.

W/S drive, mouse steers the whole tank, A/D add turning, Space jumps,
and left click fires. Escape releases the mouse. Click the arena to resume,
or use Return to menu to leave. Controls and Quit are on the title menu.
Settings on the title menu or after Escape in play adjusts fullscreen,
volume and mouse sensitivity. The arena keeps running while it is open.
Confirm display changes within 15 seconds or they revert. F11 returns to
a safe window and releases the mouse. Back discards unsaved settings.
Closing Settings leaves the mouse free; click the arena to resume controls.
For friends on the same local network, the host shows an address and port.
Copy address for a friend copies only the address; enter the port separately
on Join a Match. A local-only match cannot accept players on other computers.
If several addresses are found, press Escape and use Address to share to
choose the one on your friend's network. If they cannot join, try another.
The copy button says Address copied briefly; the port is still separate.

Saved addresses and logs live in:
%APPDATA%\Godot\app_userdata\TankArena
To update, close the game and extract the complete new build into a new
folder. Open its TankArena.exe; keep the old folder until the new one works.
Saved addresses remain in your user folder. Do not merge build folders.
Player preferences are in player_settings.json beside saved_servers.json.

This is an unsigned private prototype using the internal TankArena codename.
Distribution review and the project's public license/name decision are pending.
Godot license information: https://godotengine.org/license
Bundled software notices: THIRD_PARTY_NOTICES.txt and the licenses folder.
Privacy information: PRIVACY.txt describes saved files, logs, network sharing
and clipboard use. Connections are unencrypted; use trusted hosts/networks.
Keep this staging build local until its bundled notices and sharing scope
have been reviewed. Report the version and source revision from
build-manifest.json with any problem. Share logs only after checking them
for private addresses and local paths.
