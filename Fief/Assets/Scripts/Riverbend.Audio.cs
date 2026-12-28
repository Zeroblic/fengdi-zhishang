using UnityEngine;

namespace Fief
{
    public sealed partial class Riverbend
    {
        // A single cue per IMGUI event: a committed action replaces the plain button click.
        enum Cue
        {
            None, Click, Site, More, Less, Build, Upgrade, Auto, Unavailable,
            Ledger, Research, Income, Expense, Settle, Urgent, Map, Year
        }

        readonly AudioClip[] cues = new AudioClip[(int)Cue.Year + 1];
        readonly AudioSource[] score = new AudioSource[3];
        readonly float[] blend = new float[3];
        // Match the perceived levels of the three different public-domain recordings.
        static readonly float[] Trim = { .42f, 1f, .84f };
        static readonly string[] Levels = { "关", "低", "中", "高" };
        static readonly float[] Gain = { 0f, .48f, 1f, 1.45f };
        int musicLevel = 2, fxLevel = 2;
        AudioSource effects;
        Cue pending;
        float nextStepSound;

        AudioSource MakeSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            return source;
        }

        void InitAudio()
        {
            if (FindAnyObjectByType<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();

            string[] names = { "A_O_Padua", "B_Riches", "C_Fuions_de_ci" };
            for (int i = 0; i < names.Length; i++)
            {
                score[i] = MakeSource();
                score[i].loop = true;
                score[i].clip = Resources.Load<AudioClip>("Audio/Music/" + names[i]);
            }
            effects = MakeSource();
            effects.volume = .62f * Gain[fxLevel];
            void Load(Cue id, string file) =>
                cues[(int)id] = Resources.Load<AudioClip>("Audio/SFX/" + file);
            Load(Cue.Click, "ui_click");
            Load(Cue.Site, "site_select");
            Load(Cue.More, "staff_plus");
            Load(Cue.Less, "staff_minus");
            Load(Cue.Build, "build");
            Load(Cue.Upgrade, "upgrade");
            Load(Cue.Auto, "auto_jobs");
            Load(Cue.Unavailable, "unavailable");
            Load(Cue.Ledger, "ledger_open");
            Load(Cue.Research, "research");
            Load(Cue.Income, "trade_in");
            Load(Cue.Expense, "trade_out");
            Load(Cue.Settle, "settle");
            Load(Cue.Urgent, "urgent");
            Load(Cue.Map, "map");
            Load(Cue.Year, "year_review");
        }

        // No restart when opening panels. Resolve against the live state, including aid and resets.
        void Update()
        {
            int target = cover ? 0 : chapter.Crisis == 2 ? 2 : 1;
            float step = Time.unscaledDeltaTime / 1.25f;
            for (int i = 0; i < score.Length; i++)
            {
                var source = score[i];
                if (!source || !source.clip) continue;
                bool active = i == target;
                if (active && !source.isPlaying) source.Play();
                blend[i] = Mathf.MoveTowards(blend[i], active ? 1 : 0, step);
                source.volume = .34f * Gain[musicLevel] * Trim[i] * blend[i];
                if (!active && blend[i] == 0 && source.isPlaying) source.Stop();
            }
        }

        void AudioButtons(float x, float y, float width)
        {
            float half = (width - 12) / 2;
            if (Button(R(x,y,half,42), "音乐：" + Levels[musicLevel], false, true, "点击切换音量", 18))
                musicLevel = (musicLevel + 1) % Levels.Length;
            if (Button(R(x+half+12,y,half,42), "音效：" + Levels[fxLevel], false, true, "点击切换音量", 18))
            {
                fxLevel = (fxLevel + 1) % Levels.Length;
                effects.volume = .62f * Gain[fxLevel];
                if (fxLevel == 0) effects.Stop();
            }
        }

        void PlayFeedback()
        {
            Cue sound = pending;
            pending = Cue.None;
            if (sound == Cue.None && pointerUsed) sound = Cue.Click;
            var clip = cues[(int)sound];
            if (!clip || fxLevel == 0) return;
            if (sound == Cue.More || sound == Cue.Less || sound == Cue.Unavailable)
            {
                if (Now < nextStepSound) return;
                nextStepSound = Now + .065f;
            }
            effects.PlayOneShot(clip);
        }
    }
}
