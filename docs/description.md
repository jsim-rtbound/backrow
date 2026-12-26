# Back Row

**Back Row is a chair.** You sit in it, and you see your slide the way that chair sees it: how small the letters get, and whose head is in front of them.

A slide is judged on a laptop, from half a metre away. It is read from row nine. Back Row lets the person who made the slide sit in row nine first.

## The opening room

168 seats, one ordinary slide with seven lines. Only 18 seats can read all seven.

The usual advice is bigger type. Press the button, and every line grows to 24 points, the size the last row needs. Now 19 seats can read everything. One more seat, because the last line is still behind the heads. Press again to move that line up, and it's 100.

## What you can do in it

**Sit anywhere.** Slide a finger over the seating plan. The view changes with every seat: angle, distance, blur, heads.

**Read the verdict.** Each line is clear, hard, too small, or behind a head. Each seat is coloured by how many lines it can read.

**Change eyes.** 20/20, 20/40 or 20/100.

**Use your own.** Type your lines, or open a picture of your slide. Set the screen, its height, the rows, the first row and the slope of the floor. Four ready-made rooms get you close.

**Send someone to the back.** A link holds the room, the slide and the seat.

## How it decides

An eye chart calls sight 20/20 when a person can just make out letters five minutes of arc tall. Back Row measures how tall your small letters look from each seat and asks for twice that, so reading is comfortable instead of just possible. For heads, it draws a line from your eye to the slide and checks who is sitting on it.

It doesn't know about glare, a weak projector or pale grey text. Those only make things worse.

## Built with Uno Platform

Uno.Sdk 7.0.22 on .NET 10, one project, two targets: WebAssembly and desktop. The view from the seat and the seating plan are `SKCanvasElement` controls in a XAML page. The view is a small camera written in C#: it projects the slide, blurs it by what the eye would lose, and puts the heads in front. The optics are in a separate .NET library with eight tests. One of them checks the head test against a slow walk along the line of sight. The Uno Platform docs MCP answered the framework questions.

## AI tools, all of them

1. Claude Code with Claude Opus 5.6 wrote the code, the tests, the drawing code and the text, this page included, from a brief.
2. Uno Platform docs MCP searched and fetched the documentation.
3. Kokoro, an open speech model run locally, reads the voice-over in the video.

The app has no AI in it. A slide you open stays on your device.

## Credits

Zilla Slab, IBM Plex Sans and IBM Plex Mono, SIL Open Font License. Video music: "Rainbows" by Kevin MacLeod (incompetech.com), CC BY 4.0.
