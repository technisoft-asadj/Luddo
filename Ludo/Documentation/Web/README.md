# Room link web page

These files go to the root of the GitHub Pages repository `technisoft-asadj/technisoft-asadj.github.io`:

- `ludofight/join/index.html` - the page a shared room link opens when the game does not open by itself.
- `.well-known/assetlinks.json` - tells Android the game may open those links directly.
- `_config.yml` - makes GitHub Pages serve the `.well-known` folder and keeps the site's home page as it was.

The fingerprints in `assetlinks.json` are the Play app signing key and the upload key.
The link format is in `Assets/_Game/Scripts/Core/RoomLink.cs`; the same host and path are in `Assets/Plugins/Android/LudoRoomLinks.androidlib/AndroidManifest.xml`.
