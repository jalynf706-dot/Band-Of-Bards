using System;
using System.Collections.Concurrent;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using Melanchall.DryWetMidi.Core;
using Melanchall.DryWetMidi.Multimedia;

// Alias avoids clash with UnityEngine.InputSystem.InputDevice
using MidiInputDevice = Melanchall.DryWetMidi.Multimedia.InputDevice;

public class FestivalLute : MonoBehaviour
{
    [Header("Audio")]
    public AudioSource luteSource;

    [Header("MIDI")]
    [Tooltip("Part of the device name to look for (case-insensitive).")]
    public string deviceNameContains = "Simmons";

    [Tooltip("If true, MIDI velocity controls volume.")]
    public bool velocityControlsVolume = true;

    private MidiInputDevice _midiDevice;

    // MIDI events arrive on a background thread, so queue them for Update()
    private readonly ConcurrentQueue<float> _hitQueue = new ConcurrentQueue<float>();

    void OnEnable()
    {
        OpenSimmons();
    }

    void OnDisable()
    {
        CloseMidiDevice();
    }

    void OnDestroy()
    {
        CloseMidiDevice();
    }

    void OpenSimmons()
    {
        try
        {
            var all = MidiInputDevice.GetAll().ToList();

            var match = all.FirstOrDefault(d =>
                d.Name.IndexOf(deviceNameContains, StringComparison.OrdinalIgnoreCase) >= 0);

            // GetAll() creates a new object per device, so dispose the ones we don't use
            foreach (var d in all)
            {
                if (d != match) d.Dispose();
            }

            if (match == null)
            {
                Debug.LogWarning($"No MIDI input device containing \"{deviceNameContains}\" found. " +
                                 $"Available: {string.Join(", ", all.Select(d => d.Name))}");
                return;
            }

            _midiDevice = match;
            _midiDevice.EventReceived += OnMidiEventReceived;
            _midiDevice.StartEventsListening();
            Debug.Log($"MIDI device connected: {_midiDevice.Name}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to open MIDI device: {e.Message}");
        }
    }

    void CloseMidiDevice()
    {
        if (_midiDevice == null) return;

        _midiDevice.EventReceived -= OnMidiEventReceived;
        _midiDevice.StopEventsListening();
        _midiDevice.Dispose();
        _midiDevice = null;
    }

    // Runs on a background thread. Do NOT touch Unity objects here.
    void OnMidiEventReceived(object sender, MidiEventReceivedEventArgs e)
    {
        // A NoteOn with velocity 0 is effectively a NoteOff, so ignore it
        if (e.Event is NoteOnEvent noteOn && noteOn.Velocity > 0)
        {
            _hitQueue.Enqueue(noteOn.Velocity / 127f);
        }
    }

    void Update()
    {
        // Drain drum hits on the main thread
        while (_hitQueue.TryDequeue(out var velocity))
        {
            PlayLiveLute(velocity, true);
        }

        // Keyboard / Gamepad fallback
        if (
            (Keyboard.current != null &&
             Keyboard.current.spaceKey.wasPressedThisFrame)
            ||
            (Gamepad.current != null &&
             Gamepad.current.buttonSouth.wasPressedThisFrame)
        )
        {
            PlayLiveLute(1f, false);
        }
    }

    void PlayLiveLute(float velocity, bool fromMidi)
    {
        if (luteSource == null) return;

        // Slight random pitch for an organic feel
        luteSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);

        luteSource.volume = (velocityControlsVolume && fromMidi)
            ? Mathf.Clamp01(velocity)
            : 1f;

        luteSource.Play();
    }
}