extends Node

var audio := AudioStreamPlayer.new()
var music: AudioStreamPlayer
var tone_cache: Dictionary = {}
var settings: Dictionary

func setup(options: Dictionary) -> void:
	settings = options
	add_child(audio)
	audio.max_polyphony = 6
	make_music()

func set_running(running: bool) -> void:
	if music:
		music.volume_db = linear_to_db(float(settings.music) * (0.22 if running else 0.12))

func tone(frequency: float, duration: float, volume := 0.25) -> void:
	if settings.volume <= 0 or "--self-test" in OS.get_cmdline_user_args():
		return
	var key := "%d:%d" % [int(frequency), int(duration * 100)]
	if not tone_cache.has(key):
		var data := PackedByteArray()
		var count := int(duration * 22050)
		data.resize(count * 2)
		for i in range(count):
			var value := sin(TAU * frequency * i / 22050.0) * exp(-5.0 * i / count) * sin(PI * i / count)
			data.encode_s16(i * 2, int(value * 16000))
		var stream := AudioStreamWAV.new()
		stream.format = AudioStreamWAV.FORMAT_16_BITS
		stream.mix_rate = 22050
		stream.data = data
		tone_cache[key] = stream
	audio.stream = tone_cache[key]
	audio.volume_db = linear_to_db(maxf(0.001, volume * float(settings.volume)))
	audio.play()

func make_music() -> void:
	if "--self-test" in OS.get_cmdline_user_args():
		return
	# Original eight-second electronic loop. No third-party audio assets required.
	var data := PackedByteArray()
	var sample_count := 22050 * 8
	data.resize(sample_count * 2)
	var notes := [130.81, 164.81, 196.0, 220.0, 130.81, 164.81, 246.94, 196.0]
	for i in range(sample_count):
		var t := float(i) / 22050.0
		var beat := fmod(t, 0.5)
		var step := fmod(t, 0.25)
		var note: float = notes[int(t * 4) % notes.size()]
		var bass := sin(TAU * note * step) * exp(-step * 18) * 0.25
		var melody := sin(TAU * note * 2 * step) * exp(-step * 24) * 0.12
		var kick := sin(TAU * (55 * beat + 6 * (1 - exp(-beat * 30)))) * exp(-beat * 25) * 0.4
		var hat := sin(TAU * 7200 * t) * sin(TAU * 11300 * t) * exp(-step * 65) * 0.08
		data.encode_s16(i * 2, int(clampf(bass + melody + kick + hat, -1, 1) * 28000))
	var stream := AudioStreamWAV.new()
	stream.format = AudioStreamWAV.FORMAT_16_BITS
	stream.mix_rate = 22050
	stream.data = data
	stream.loop_mode = AudioStreamWAV.LOOP_FORWARD
	stream.loop_end = sample_count
	music = AudioStreamPlayer.new()
	add_child(music)
	music.stream = stream
	music.volume_db = -30
	music.play()

func _exit_tree() -> void:
	if audio:
		audio.stop()
		audio.stream = null
	if music:
		music.stop()
		music.stream = null
	tone_cache.clear()
