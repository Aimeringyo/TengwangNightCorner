"""Encode the Unity-rendered PNG frames into a 24-second H.264 MP4 with Blender VSE."""

from pathlib import Path

import bpy


PROJECT_DIR = Path(__file__).resolve().parent.parent
VIDEO_DIR = PROJECT_DIR / "Evidence" / "Video"
FRAMES_DIR = VIDEO_DIR / "frames"
OUTPUT_PATH = VIDEO_DIR / "TengwangNight_VR_Demo_v1.mp4"

frame_files = sorted(FRAMES_DIR.glob("frame_*.png"))
if len(frame_files) != 600:
    raise RuntimeError(f"Expected 600 rendered frames, found {len(frame_files)}")

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = "TengwangDemoEncoding"
scene.render.resolution_x = 1280
scene.render.resolution_y = 720
scene.render.resolution_percentage = 100
scene.render.fps = 25
scene.render.fps_base = 1.0
scene.frame_start = 1
scene.frame_end = len(frame_files)
scene.render.image_settings.media_type = "VIDEO"
scene.render.image_settings.file_format = "FFMPEG"
scene.render.ffmpeg.format = "MPEG4"
scene.render.ffmpeg.codec = "H264"
scene.render.ffmpeg.constant_rate_factor = "HIGH"
scene.render.ffmpeg.ffmpeg_preset = "GOOD"
scene.render.ffmpeg.audio_codec = "NONE"
scene.render.filepath = str(OUTPUT_PATH)
scene.render.use_file_extension = True
scene.render.film_transparent = False
scene.view_settings.view_transform = "Standard"
scene.view_settings.look = "None"
scene.view_settings.exposure = 0.0
scene.view_settings.gamma = 1.0

scene.sequence_editor_create()
strips = scene.sequence_editor.strips
strip = strips.new_image(
    name="UnityFrames",
    filepath=str(frame_files[0]),
    channel=1,
    frame_start=1,
    fit_method="ORIGINAL",
)
for frame_file in frame_files[1:]:
    strip.elements.append(frame_file.name)
try:
    strip.colorspace_settings.name = "sRGB"
except Exception:
    pass

print(f"ENCODING_START frames={len(frame_files)} output={OUTPUT_PATH}")
bpy.ops.render.render(animation=True)
print(f"ENCODING_DONE output={OUTPUT_PATH} exists={OUTPUT_PATH.exists()} size={OUTPUT_PATH.stat().st_size if OUTPUT_PATH.exists() else 0}")
