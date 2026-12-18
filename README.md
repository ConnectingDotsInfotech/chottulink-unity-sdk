# ChottuLink Unity SDK

Dynamic links, deep links and attribution for Unity (Android and iOS).

This page covers installation and a quick start. For the full guides, see the
[ChottuLink documentation](https://docs.chottulink.com/get-started/unity-setup).

## Installation

Use **one** of the two methods below. Do not install both in the same project, or Unity will
report duplicate classes.

### Option A: Unity Package Manager (git URL)

In Unity, open **Window → Package Manager → + → Add package from git URL…** and enter:

```
https://github.com/ConnectingDotsInfotech/chottulink-unity-sdk.git#v1.0.0-beta.2
```

Replace `v1.0.0` with the release you want. Git must be installed on your computer.

You can also add it to `Packages/manifest.json`:

```json
"com.chottulink.unitysdk": "https://github.com/ConnectingDotsInfotech/chottulink-unity-sdk.git#v1.0.0-beta.2"
```

### Option B: `.unitypackage`

Download the `.unitypackage` from the
[Releases page](https://github.com/ConnectingDotsInfotech/chottulink-unity-sdk/releases) and import
it with **Assets → Import Package → Custom Package…**.

To switch from `.unitypackage` to UPM, delete the `Assets/ChottuLink` folder first, then add the
package by git URL.

### Requirements

- Unity 2021.3 or newer
- Android: the SDK's Java dependencies (Gson, OkHttp, Install Referrer) are added to the Gradle
  build automatically. You do not need to edit `mainTemplate.gradle`.
- iOS: `ChottuLinkSDK.xcframework` is linked and embedded automatically.

### Platform setup

Receiving links needs a small one-time setup on each platform: an intent filter and an
`onNewIntent` call on Android, and Associated Domains on iOS. Follow the
[Unity setup guide](https://docs.chottulink.com/get-started/unity-setup).

## Quick start

### 1. Initialize

Get your API key from the ChottuLink dashboard and call `Init` once when your app starts.

```csharp
void Start()
{
    ChottuLink.Init("your_api_key");
}
```

### 2. Create a link

`domain` and `link` are required. Everything else is optional.

```csharp
var parameters = new CLDynamicLinkParameters
{
    domain = "yourapp.chottu.link",
    link = "https://example.com/product/42"
};

ChottuLink.CreateDynamicLink(parameters,
    shortLink => Debug.Log("Created: " + shortLink),
    error => Debug.LogError("Error: " + error));
```

More options (UTM fields, social preview, behaviour per platform, custom path):
[Create links in Unity](https://docs.chottulink.com/create-links/unity-create).

### 3. Receive a link

Subscribe to `OnLinkReceived`. It fires when the app is opened from a ChottuLink.

```csharp
void OnEnable()  { ChottuLink.OnLinkReceived += OnLink; }
void OnDisable() { ChottuLink.OnLinkReceived -= OnLink; }

void OnLink(string link)
{
    Debug.Log("Link received: " + link);

    // Optional: get the destination URL behind the short link.
    ChottuLink.GetAppLinkDataFromUrl(link,
        resolved => Debug.Log("Destination: " + resolved.link),
        error => Debug.LogError("Error: " + error));
}
```

More details: [Receive links in Unity](https://docs.chottulink.com/receive-link/unity-receive).

## Documentation

| Topic | Link |
|---|---|
| Setup (Android, iOS, init) | https://docs.chottulink.com/get-started/unity-setup |
| Create links | https://docs.chottulink.com/create-links/unity-create |
| Receive links | https://docs.chottulink.com/receive-link/unity-receive |
