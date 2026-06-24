# Security policy

## Supported versions

Security fixes are applied to the current default branch and latest public release.

## Reporting a vulnerability

Do not open a public issue for a vulnerability that could enable code execution, unsafe plugin loading, path traversal, destructive file access, or dependency compromise. Contact the maintainer privately at `robinson.michael.allen@gmail.com` with a description, reproduction steps, affected versions, and suggested mitigation when available.

Playroma Music loads optional native libraries, SoundFonts, MIDI files, JSON documents, and plugin DLLs. Only use files and plugins from sources you trust. Plugin DLLs execute with the permissions of the current user.
