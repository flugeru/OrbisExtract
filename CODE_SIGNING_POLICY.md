# Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

This policy applies to the Windows installer and the Windows program files of [OrbisExtract](https://github.com/flugeru/OrbisExtract). The first release signed under it has not been published yet; until then, downloads are unsigned.

## What is signed

Only binaries built from this repository by the project's own GitHub Actions workflow. Nothing is signed from a developer's computer. Third-party files that ship inside the packages (the .NET runtime, Avalonia and other libraries listed in the [third-party notices](THIRD-PARTY-NOTICES.md)) are included as their authors published them and are not signed by this project.

## Roles

OrbisExtract has one maintainer.

- Authors, reviewers and approvers: [flugeru](https://github.com/flugeru)

Every signing request is approved by hand by the approver, after checking that the release was built by the workflow from the tagged source. Changes proposed by anyone else are reviewed by the maintainer before they are merged. The maintainer's GitHub and SignPath accounts use multi-factor authentication.

## Privacy policy

OrbisExtract does not collect or send personal data. Its only network request is to download the public file `update.json` from this repository on GitHub, to tell the user when a new version exists. It sends nothing about the user, the computer or the extracted files. The installer makes no network requests.

## What the installer changes

It copies the program to the chosen folder (by default under Program Files), adds a Start menu entry, optionally a desktop shortcut, and an entry in Windows' installed apps list. It includes an uninstaller that removes all of this. Settings and extraction history live in the user's own profile and are kept on uninstall.

## Reporting a problem

Open an issue on the [issue tracker](https://github.com/flugeru/OrbisExtract/issues), or follow [SECURITY.md](SECURITY.md) for vulnerabilities.
