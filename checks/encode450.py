import bpy
from pathlib import Path
root=Path(__file__).resolve().parent
frames=sorted((root/"motion").glob("m*.png"))
assert len(frames)==644
scene=bpy.context.scene
scene.frame_start=1
scene.frame_end=len(frames)
r=scene.render
r.resolution_x=960
r.resolution_y=540
r.resolution_percentage=100
r.fps=40
r.fps_base=1
r.use_sequencer=True
r.filepath=str(root/"running450.mp4")
scene.view_settings.view_transform='Standard'
if hasattr(r.image_settings,'media_type'):
    r.image_settings.media_type='VIDEO'
else:
    r.image_settings.file_format='FFMPEG'
r.ffmpeg.format='MPEG4'
r.ffmpeg.codec='H264'
r.ffmpeg.constant_rate_factor='HIGH'
r.ffmpeg.ffmpeg_preset='GOOD'
editor=scene.sequence_editor_create()
strip=editor.strips.new_image('Movement',str(frames[0]),1,1)
for f in frames[1:]:
    strip.elements.append(f.name)
assert strip.frame_final_duration==len(frames)
bpy.ops.render.render(animation=True)
print("Frames",len(frames),"video",r.filepath)
