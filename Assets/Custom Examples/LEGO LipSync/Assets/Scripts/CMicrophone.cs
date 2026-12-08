
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using System.IO;
using System;

//====================================================================================================
//          CMicrophone
//====================================================================================================

public class CMicrophone : MonoBehaviour
{
    //================================================================================================
    // MEMBERS
    //================================================================================================

    public enum EAudioFrequency
    {
        _44100Hz = 44100,
        _48000Hz = 48000,
        _96000Hz = 96000
    }

    [SerializeField]
    private AudioMixerGroup m_AudioMixerGroup;

    private bool m_bAudioLoop = true;

    [SerializeField]
    private int m_iMicSourceIndex = 0;

    [SerializeField]
    private string[] m_sMicSourceName;

    [SerializeField]
    private string m_sSelectedMicSource;

    [SerializeField, Range(1, 3599)]
    private int m_iClipLengthInSeconds = 1;

    [SerializeField]
    private EAudioFrequency m_EAudioFrequency =
        EAudioFrequency._44100Hz;

    [SerializeField, Range(-1.0f, 2.0f)]
    private float m_fPlaybackDelay = 0.1f;

    [SerializeField]
    private bool m_InitAsMute = false;

    private int m_iFrequency = 44100;

    private AudioClip m_MicInputClip;

    private AudioSource m_AudioSource;

    private CMouthAnalyzer m_CMouthAnalyzer = null;

#if !UNITY_WEBGL
    private bool isRecording = false;
#endif

    //================================================================================================
    // INIT
    //================================================================================================

    private void Awake()
    {
        m_CMouthAnalyzer = GetComponent<CMouthAnalyzer>();

#if !UNITY_WEBGL

        LookUpMicrophoneDevices();
        InitialiseMicrophoneInput();

#else

        // WebGL: Create an AudioSource without microphone input.
        m_AudioSource = CreateNewNativeSource(true);
        m_AudioSource.mute = m_InitAsMute;

#endif
    }

    //================================================================================================
    // MUTATORS / ACCESSORS
    //================================================================================================

    public bool GetLooping()
    {
        return m_bAudioLoop;
    }

    public int GetLength()
    {
        return m_iClipLengthInSeconds;
    }

    public int GetFrequency()
    {
        return m_iFrequency;
    }

    public float GetPlayDelay()
    {
        return m_fPlaybackDelay;
    }

    public string GetCurrentMicInput()
    {
        return m_sSelectedMicSource;
    }

    public void ToggleSound(bool bMute)
    {
        if (m_AudioSource != null)
            m_AudioSource.mute = bMute;
    }

    public void SetMixerGroupAttun(float fVal)
    {
        if (m_AudioMixerGroup != null)
            m_AudioMixerGroup.audioMixer.SetFloat(
                m_AudioMixerGroup.name,
                fVal
            );
    }

    public void SetMicrophoneVolume(float fVal)
    {
        if (m_AudioSource != null)
            m_AudioSource.volume = fVal;
    }

    //================================================================================================
    // AUDIO SOURCE
    //================================================================================================

    public AudioSource CreateNewNativeSource(bool bLoop)
    {
        m_bAudioLoop = bLoop;

        GameObject mGO = new GameObject("MicrophoneAudioSource");

        mGO.transform.parent = transform;

        AudioSource mAS = mGO.AddComponent<AudioSource>();

        mAS.outputAudioMixerGroup = m_AudioMixerGroup;
        mAS.loop = m_bAudioLoop;
        mAS.mute = false;

        return mAS;
    }

    //================================================================================================
    // MICROPHONE INPUT
    // DESKTOP / MOBILE ONLY - EXCLUDED FROM WEBGL
    //================================================================================================

#if !UNITY_WEBGL

    public void InitialiseMicrophoneInput()
    {
        m_iFrequency = (int)m_EAudioFrequency;

        if (Microphone.devices.Length == 0)
        {
            Debug.LogWarning("CMicrophone: No microphone devices found.");
            return;
        }

        if (m_iMicSourceIndex < 0 ||
            m_iMicSourceIndex >= Microphone.devices.Length)
        {
            m_iMicSourceIndex = 0;
        }

        if (m_AudioSource == null)
        {
            InitialiseNativeAudio(
                Microphone.devices[m_iMicSourceIndex],
                m_bAudioLoop,
                m_iClipLengthInSeconds,
                m_iFrequency,
                m_fPlaybackDelay
            );
        }

        if (m_CMouthAnalyzer == null)
            m_CMouthAnalyzer = GetComponent<CMouthAnalyzer>();
    }

    public void LookUpMicrophoneDevices()
    {
        m_sMicSourceName = new string[Microphone.devices.Length];

        for (int i = 0; i < Microphone.devices.Length; ++i)
        {
            m_sMicSourceName[i] = Microphone.devices[i];
        }
    }

    private IEnumerator WaitForMicrophone()
    {
        float mTimer = 0.0f;

        while (Microphone.GetPosition(m_sSelectedMicSource) <= 0 &&
               mTimer < 5.0f)
        {
            mTimer += Time.deltaTime;
            yield return null;
        }
    }

    public void InitialiseNativeAudioPlayback(
        AudioSource mAS,
        string sInputSource,
        int iLengthSec,
        int iFrequency,
        float fDelay)
    {
        m_sSelectedMicSource = sInputSource;
        m_iClipLengthInSeconds = iLengthSec;
        m_iFrequency = iFrequency;

        m_MicInputClip = Microphone.Start(
            sInputSource,
            m_bAudioLoop,
            iLengthSec,
            iFrequency
        );

        mAS.clip = m_MicInputClip;
        mAS.ignoreListenerPause = true;

        StartCoroutine(WaitForMicrophone());

        mAS.Play();
    }

    private void InitialiseNativeAudio(
        string sInputSource,
        bool bLoop,
        int iLengthSec,
        int iFrequency,
        float fDelay)
    {
        if (m_AudioSource != null)
            Destroy(m_AudioSource.gameObject);

        m_AudioSource = CreateNewNativeSource(bLoop);

        InitialiseNativeAudioPlayback(
            m_AudioSource,
            sInputSource,
            iLengthSec,
            iFrequency,
            fDelay
        );

        m_AudioSource.mute = m_InitAsMute;
    }

    public void ChangeInputSource(
        string sInputSource,
        bool bLoop,
        int iLengthSec,
        int iFrequency,
        float fDelay)
    {
        if (!string.IsNullOrEmpty(m_sSelectedMicSource))
            Microphone.End(m_sSelectedMicSource);

        if (m_AudioSource != null)
            Destroy(m_AudioSource.gameObject);

        m_AudioSource = CreateNewNativeSource(bLoop);

        InitialiseNativeAudioPlayback(
            m_AudioSource,
            sInputSource,
            iLengthSec,
            iFrequency,
            fDelay
        );

        m_AudioSource.mute = m_InitAsMute;
    }

    public void DestroyInputSource()
    {
        if (!string.IsNullOrEmpty(m_sSelectedMicSource))
            Microphone.End(m_sSelectedMicSource);

        if (m_AudioSource != null)
        {
            Destroy(m_AudioSource.gameObject);
            m_AudioSource = null;
        }
    }

    public void Reinitialise()
    {
        if (Microphone.devices.Length == 0)
            return;

        if (m_iMicSourceIndex >= Microphone.devices.Length ||
            m_iMicSourceIndex < 0)
        {
            m_iMicSourceIndex = 0;
        }

        ChangeInputSource(
            Microphone.devices[m_iMicSourceIndex],
            m_bAudioLoop,
            m_iClipLengthInSeconds,
            m_iFrequency,
            m_fPlaybackDelay
        );
    }

    //================================================================================================
    // RECORDING
    //================================================================================================

    public void StartRecording()
    {
        if (m_AudioSource == null)
            return;

        if (Microphone.devices.Length == 0)
            return;

        if (isRecording)
            return;

        isRecording = true;

        m_AudioSource.clip = Microphone.Start(
            m_sSelectedMicSource,
            m_bAudioLoop,
            m_iClipLengthInSeconds,
            m_iFrequency
        );

        StartCoroutine(WaitForMicrophone());

        m_AudioSource.Play();
    }

    public void StopRecordingAndSave()
    {
        if (!isRecording)
            return;

        isRecording = false;

        Microphone.End(m_sSelectedMicSource);

        SaveRecording(m_AudioSource.clip, "Recording.wav");
    }

    private void SaveRecording(AudioClip clip, string filename)
    {
        if (clip == null)
            return;

        string path = Path.Combine(
            Application.persistentDataPath,
            filename
        );

        Debug.Log("Saving recording to: " + path);

        using (FileStream fileStream = new FileStream(
            path,
            FileMode.Create))
        {
            byte[] wavData = ConvertToWAV(clip);

            fileStream.Write(wavData, 0, wavData.Length);
        }
    }

    private byte[] ConvertToWAV(AudioClip clip)
    {
        float[] samples = new float[clip.samples * clip.channels];

        clip.GetData(samples, 0);

        int byteCount = samples.Length * sizeof(short);

        byte[] bytes = new byte[44 + byteCount];

        Buffer.BlockCopy(
            System.Text.Encoding.UTF8.GetBytes("RIFF"),
            0, bytes, 0, 4
        );

        BitConverter.GetBytes(36 + byteCount).CopyTo(bytes, 4);

        Buffer.BlockCopy(
            System.Text.Encoding.UTF8.GetBytes("WAVE"),
            0, bytes, 8, 4
        );

        Buffer.BlockCopy(
            System.Text.Encoding.UTF8.GetBytes("fmt "),
            0, bytes, 12, 4
        );

        BitConverter.GetBytes(16).CopyTo(bytes, 16);
        BitConverter.GetBytes((short)1).CopyTo(bytes, 20);
        BitConverter.GetBytes((short)clip.channels).CopyTo(bytes, 22);
        BitConverter.GetBytes(clip.frequency).CopyTo(bytes, 24);

        BitConverter.GetBytes(
            clip.frequency * clip.channels * sizeof(short)
        ).CopyTo(bytes, 28);

        BitConverter.GetBytes(
            (short)(clip.channels * sizeof(short))
        ).CopyTo(bytes, 32);

        BitConverter.GetBytes((short)16).CopyTo(bytes, 34);

        Buffer.BlockCopy(
            System.Text.Encoding.UTF8.GetBytes("data"),
            0, bytes, 36, 4
        );

        BitConverter.GetBytes(byteCount).CopyTo(bytes, 40);

        int offset = 44;

        for (int i = 0; i < samples.Length; i++)
        {
            float clampedSample = Mathf.Clamp(samples[i], -1f, 1f);

            short sample = (short)(clampedSample * short.MaxValue);

            BitConverter.GetBytes(sample).CopyTo(bytes, offset);

            offset += 2;
        }

        return bytes;
    }

#endif

    //================================================================================================
    // UPDATE
    //================================================================================================

    private void Update()
    {
#if !UNITY_WEBGL

        if (Input.GetKeyUp(KeyCode.Alpha1))
        {
            Reinitialise();
        }

        if (Input.GetKeyUp(KeyCode.R))
        {
            StartRecording();
        }
        else if (Input.GetKeyUp(KeyCode.S))
        {
            StopRecordingAndSave();
        }

#endif
    }

    //================================================================================================
    // FIXED UPDATE - LIPSYNC ANALYSIS
    //================================================================================================

    private void FixedUpdate()
    {
        if (m_CMouthAnalyzer == null)
            return;

        if (m_AudioSource == null)
            return;

        float[] fSamples = m_CMouthAnalyzer.GetSamplesRaw();

        FFTWindow fftWindow = m_CMouthAnalyzer.GetFFTWindowType();

        m_AudioSource.GetSpectrumData(
            fSamples,
            0,
            fftWindow
        );

        m_CMouthAnalyzer.SetSamplesRaw(fSamples);

        m_CMouthAnalyzer.AnalyzeSpectrum(
            m_CMouthAnalyzer.GetSamplesRaw()
        );
    }
}
