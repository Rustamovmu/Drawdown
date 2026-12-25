import bpy,sys,os
d,wav,out=sys.argv[sys.argv.index("--")+1:][:3]; mb=float(sys.argv[sys.argv.index("--")+4])
f=sorted(x for x in os.listdir(d) if x.endswith('.jpg')); s=bpy.context.scene; s.sequence_editor_create(); e=s.sequence_editor; st=e.strips if hasattr(e,'strips') else e.sequences
p=st.new_image('film',os.path.join(d,f[0]),1,1)
for x in f[1:]: p.elements.append(x)
st.new_sound('sound',wav,2,1)
s.frame_start,s.frame_end=1,len(f); r=s.render; r.resolution_x,r.resolution_y,r.resolution_percentage=1920,1080,100; r.fps=30; r.use_sequencer=True; r.use_compositing=False
s.view_settings.view_transform='Standard'; s.sequencer_colorspace_settings.name='sRGB'; r.image_settings.media_type='VIDEO'; r.image_settings.file_format='FFMPEG'
g=r.ffmpeg; g.format='MPEG4'; g.codec='H264'; g.constant_rate_factor='NONE'; g.video_bitrate=int(mb*1000); g.maxrate=int(mb*1500); g.minrate=0; g.buffersize=int(mb*2000); g.gopsize=30; g.ffmpeg_preset='GOOD'; g.audio_codec='AAC'; g.audio_bitrate=256; g.audio_mixrate=48000
s.render.filepath=out; bpy.ops.render.render(animation=True); print('written',out,os.path.getsize(out)/1e6,'MB',len(f))
