# Code signing policy

**Status: DocDot is not signed yet.** No application has been approved. This document describes how releases will be signed.

Once an application is approved: Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

## What gets signed

Only binaries built from the source code of this repository by an automated build. Third-party files are not signed with the project certificate.

## Roles

- Author and committer: [Falk-alt](https://github.com/Falk-alt)
- Reviewer of outside contributions: Falk-alt
- Approver of each signing request: Falk-alt

Multi-factor authentication is required for the source repository and for the signing service.

## Privacy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## System changes

Installation is per user, without administrator rights: a right-click menu, a startup entry, a folder in local application data, and a hidden `desktop.ini` file in each colored folder. An uninstaller is provided and removes them.

## Third-party components

- Inter font, SIL Open Font License 1.1 (`app/moteur/Inter-LICENCE.txt`)
