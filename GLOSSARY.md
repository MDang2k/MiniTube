# MiniTube

A small video-sharing platform: people sign up, upload videos, and anyone can watch the ones that are ready.

## Language

### People

**User**:
A person with an account who can sign in to MiniTube.
_Avoid_: Account, member, customer

**Display name**:
The public name shown next to a User's videos. Not unique: two Users may share one.
_Avoid_: Username, nickname, handle

**Owner**:
The User who uploaded a given Video. A User is the Owner of each Video they uploaded.
_Avoid_: Author, creator, uploader

### Videos

**Video**:
Something an Owner shares: a title, a description and, once uploaded, an Original. A Video exists from the moment its Owner starts an upload, before any file arrives.
_Avoid_: Clip, movie, upload (as a noun)

**Video status**:
Where a Video is in its life: `PendingUpload` (waiting for the Original), `Queued` (Original received, waiting to be processed), `Ready` (watchable by everyone) or `Failed` (could not be processed). Only `Ready` Videos are visible to anyone but their Owner.
_Avoid_: State, phase

**Original**:
The file exactly as the Owner uploaded it. Never shown to viewers.
_Avoid_: Source file, raw file, upload

**Rendition**:
A playable version made from the Original, such as the 480p MP4.
_Avoid_: Transcode, output, encoding

**Thumbnail**:
The still image shown for a Video in lists.
_Avoid_: Poster, preview, cover

**Upload URL**:
The short-lived, write-only address an Owner sends the Original to. One per Video.
_Avoid_: SAS link, signed URL (implementation terms)
