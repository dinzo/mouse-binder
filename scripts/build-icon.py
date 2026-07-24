from pathlib import Path

from PIL import Image


PROJECT_ROOT = Path(__file__).resolve().parent.parent
ASSETS = PROJECT_ROOT / "assets"
SOURCE = ASSETS / "mouse-binder-icon-v2.png"
MASTER = ASSETS / "mouse-binder-icon-master.png"
ICON = ASSETS / "mouse-binder.ico"


def main() -> None:
    image = Image.open(SOURCE).convert("RGBA")
    alpha_box = image.getchannel("A").getbbox()
    if alpha_box is None:
        raise RuntimeError("The icon source is fully transparent.")

    subject = image.crop(alpha_box)

    # Give the tall mouse silhouette more weight at 16-24 px while preserving
    # enough clear space around it for Windows' icon treatments.
    widened_width = round(subject.width * 1.22)
    subject = subject.resize(
        (widened_width, subject.height),
        Image.Resampling.LANCZOS,
    )

    master_size = 1024
    maximum_subject_size = round(master_size * 0.86)
    scale = min(
        maximum_subject_size / subject.width,
        maximum_subject_size / subject.height,
    )
    subject = subject.resize(
        (round(subject.width * scale), round(subject.height * scale)),
        Image.Resampling.LANCZOS,
    )

    master = Image.new("RGBA", (master_size, master_size), (0, 0, 0, 0))
    position = (
        (master_size - subject.width) // 2,
        (master_size - subject.height) // 2,
    )
    master.alpha_composite(subject, position)
    master.save(MASTER, optimize=True)

    master.save(
        ICON,
        format="ICO",
        sizes=[
            (16, 16),
            (20, 20),
            (24, 24),
            (32, 32),
            (40, 40),
            (48, 48),
            (64, 64),
            (128, 128),
            (256, 256),
        ],
        bitmap_format="png",
    )

    print(f"Wrote {MASTER}")
    print(f"Wrote {ICON}")


if __name__ == "__main__":
    main()
