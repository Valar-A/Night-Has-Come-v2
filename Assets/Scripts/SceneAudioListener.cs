using System.Collections.Generic;
using UnityEngine;

// Lobby and gameplay load additively. Keep the listener on the highest-priority
// active camera, including when Fusion moves the camera into a scene wrapper.
[RequireComponent(typeof(AudioListener))]
internal sealed class SceneAudioListener : MonoBehaviour
{
    private static readonly List<SceneAudioListener> Active = new();

    [SerializeField] private int _priority;
    private AudioListener _listener;

    private void OnEnable()
    {
        _listener = GetComponent<AudioListener>();
        Active.Add(this);
        Refresh();
    }

    private void OnDisable()
    {
        _listener.enabled = false;
        Active.Remove(this);
        Refresh();
    }

    private static void Refresh()
    {
        SceneAudioListener owner = null;
        foreach (var camera in Active)
            if (owner == null || camera._priority > owner._priority)
                owner = camera;

        foreach (var camera in Active)
            if (camera != owner)
                camera._listener.enabled = false;
        if (owner != null)
            owner._listener.enabled = true;
    }
}
