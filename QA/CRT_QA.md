# CRT QA / Balatro reference

Run in Unity: Tools > Scratch to Riches > QA CRT - screenshot e report. Keep Game View visible at the desired resolution. The test enters and exits Play Mode using the existing isolated QA preference profile. It captures selection, skill tree, and live gameplay at 0/25/50/82/100%. Output is Application.persistentDataPath/CRTQA/<run>/ with PNGs and crt_checks.csv.

V5 uses a 4px maximum raster at 1080p with local fine-stroke retention (not a semantic text mask), scanline depth .276, RGB mask .045, bloom .128 with highlight headroom, brightness compensation .14 and default strength 82%. UVs remain undistorted to preserve interaction alignment. No new runtime UI or asset changes.

The synthetic GPU check renders an immutable 1920x1080 fixture at the same five strengths, saving synthetic_*.png. It tests off-state identity in a central ROI, fine-stroke contrast retention >=60%, flat-panel luma ratio 0.80–1.15 and scanline modulation 3.5–35% at 82% and 100%. These are engineering acceptance thresholds, not a subjective aesthetic score. Review the broad diagonal edge and real game screenshots visually. The numerical game image metrics are descriptive: animated frames are not identical source images. Do not interpret them as pure shader measurements or a Balatro similarity score. Review performance on actual target hardware and compare with a licensed copy of Balatro manually.

References: https://dev.to/4rh1t3ct0r/how-i-reimplemented-love2d-in-rust-to-play-balatro-in-a-terminal-2ag2 and https://github.com/rosbean/balatro-dualscreen/blob/main/lua/dualscreen/render.lua . These are third-party technical references, not official source specifications. No Balatro assets or proprietary shader code are included.
