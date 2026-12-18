# ChottuLink Unity SDK

## Installation

Use **one** of the two methods below. Do not install both in the same project, or
Unity will report duplicate classes.

### Option A: Unity Package Manager (git URL)

In Unity, open **Window → Package Manager → + → Add package from git URL…** and enter:

```
https://github.com/ConnectingDotsInfotech/chottulink-unity-sdk.git#v1.0.0-beta.1
```

Replace `v1.0.0` with the release tag you want. You can also add it to
`Packages/manifest.json` directly:

```json
"com.chottulink.unitysdk": "https://github.com/ConnectingDotsInfotech/chottulink-unity-sdk.git#v1.0.0-beta.1"
```

### Option B: `.unitypackage`

Download `ChottuLink.unitypackage` from the release and import it with
**Assets → Import Package → Custom Package…**.

### Switching from `.unitypackage` to UPM

Delete the `Assets/ChottuLink` folder first, then add the package by git URL.

### Requirements

- Unity 2021.3 or newer
- Android: the SDK's Java dependencies (Gson, OkHttp, Install Referrer) are added to the
  Gradle build automatically.
- iOS: `ChottuLinkSDK.xcframework` is linked and embedded automatically after the Xcode
  project is generated.

## Public API

### Existing Dynamic Link APIs
- `Init(string apiKey)`
- `CreateDynamicLink(CLDynamicLinkParameters, Action<string> onSuccess, Action<string> onError)`
- `GetAppLinkDataFromUrl(string shortUrl, Action<ResolvedLink> onSuccess, Action<string> onError)`
- `OnLinkReceived`
- `OnLinkReceivedWithMeta`

### Parity APIs
- `Identify(CustomerMeta customerMeta, Action<string> onSuccess, Action<string> onError)`
- `TrackLead(LeadMeta leadMeta, Action<string> onSuccess, Action<string> onError)`
- `TrackConversion(ConversionMeta conversionMeta, Action<string> onSuccess, Action<string> onError)`
- `TrackEvent(string eventName, Dictionary<string, object> metadata, Action<string> onSuccess, Action<string> onError)`
- `Flush(Action<string> onSuccess, Action<string> onError)`
- `Logout(Action<string> onSuccess, Action<string> onError)`
- `OptOut(bool enabled, Action<string> onSuccess, Action<string> onError)`
- `IsOptedOut(Action<bool> onSuccess, Action<string> onError)`
- `GetAttributionData(Action<AttributionData> onSuccess, Action<string> onError)`
- `GetApiKey(Action<string> onSuccess, Action<string> onError)`

## Data Models

### `CustomerMeta`
- `id` (required)
- `name`
- `email`
- `phone`
- `emailSha256`
- `phoneSha256`

### `LeadMeta`
- `eventName`
- `metadata` (`Dictionary<string, object>`)

### `ConversionMeta`
- `revenue` (required, must be greater than 0; otherwise `onError` is called with `validation_error`)
- `currency`
- `eventName`
- `productId`
- `transactionId`
- `metadata` (`Dictionary<string, object>`)

### `AttributionData`
- `attributionType`
- `installId`
- `matchFound`
- `matchType`
- `shortUrl`
- `clickedShortUrl`
- `destinationUrl`
- `destinationWithUtm`
- `utmSource`
- `utmMedium`
- `utmCampaign`
- `utmTerm`
- `utmContent`
- `isAttributed`

## Callback Payload Contract

- Success payloads for parity APIs are returned as a JSON envelope:
  - `{"data": ...}`
- Error payloads are returned as:
  - `{"code":"...","message":"...","details":"..."}`
- Dynamic link callback payloads remain unchanged for backward compatibility.

## Migration Note

- `TrackSignup` has been renamed to `TrackLead`.
- Integrations using signup naming should migrate to lead naming in Unity code and analytics mappings.

## Out Of Scope

- Device-id helper APIs are intentionally not exposed in this Unity SDK surface.
