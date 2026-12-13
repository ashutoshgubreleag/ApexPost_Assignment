# Courier app security

| Area | Measure | Where |
|---|---|---|
| Token storage | JWT and courier id in platform `SecureStorage`; memory only if unavailable; never Preferences or files | `Services/SecureStorageTokenStore.cs` |
| Data at rest | Location and notes encrypted with AES-256-GCM; random key kept in `SecureStorage`; fails closed without it | `FieldProtector.cs`, `SecureDatabaseKey.cs` |
| Backups | `android:allowBackup="false"` | `Platforms/Android/AndroidManifest.xml` |
| Transport | HTTPS only. The development-certificate bypass is compiled only in `DEBUG` and only for `10.0.2.2` / `localhost` | `MauiProgram.cs` |
| Permissions | Network state and internet only | Android manifest |
| Secrets in the app | None; the app holds no API key or signing key | — |

## Accepted risks

* Tracking number, courier id, scan type and time stay unencrypted because local queries filter and sort on them.
* A rooted device can read memory and the Keystore-backed values while the app runs.
* No certificate pinning: the API has no fixed production certificate yet.
