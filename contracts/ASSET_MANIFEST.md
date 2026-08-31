# Asset manifest contract

Every generated runtime pack contains `conversion-manifest.json` with:

```json
{
  "schema_version": 1,
  "compiler_version": "...",
  "source_install_fingerprint": "...",
  "content_revision": "...",
  "inputs": [{"path": "logical/path", "sha256": "..."}],
  "outputs": [{"path": "runtime/path", "sha256": "...", "kind": "..."}],
  "warnings": [],
  "unsupported": []
}
```

Absolute local source paths, account data and keys must never be written to the manifest.
