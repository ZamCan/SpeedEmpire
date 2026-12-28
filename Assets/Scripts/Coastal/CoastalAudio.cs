using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SpeedEmpire.Coastal
{
    public sealed class CoastalAudio : MonoBehaviour
    {
        AudioSource motor,tyre,events,music;
        AudioClip shift,land,boost,impact;
        readonly List<AudioClip> clips=new List<AudioClip>();
        float fx=.7f,song=.28f,landingTime,impactTime;int gear;bool wasBoost;
        AudioSource Source(bool loop)
        {
            var src=gameObject.AddComponent<AudioSource>();src.playOnAwake=false;src.loop=loop;src.spatialBlend=0;return src;
        }
        AudioClip Clip(string label,float seconds,Func<float,float,float> waveform)
        {
            const int rate=22050;int n=Mathf.RoundToInt(seconds*rate);var data=new float[n];uint seed=733;
            for(int i=0;i<n;i++){seed=unchecked(seed*1664525u+1013904223u);data[i]=waveform(i/(float)rate,(seed>>8)/8388608f-1);}
            var clip=AudioClip.Create(label,n,1,rate,false);clip.SetData(data,0);clips.Add(clip);return clip;
        }
        void Awake()
        {
            motor=Source(true);tyre=Source(true);events=Source(false);music=Source(true);
            motor.clip=Clip("Four cylinder",1,(t,n)=>.37f*Mathf.Sin(2*Mathf.PI*t*48)+.16f*Mathf.Sin(2*Mathf.PI*t*96)+.12f*Mathf.Sin(2*Mathf.PI*t*144)+.055f*Mathf.Sin(2*Mathf.PI*t*240));
            tyre.clip=Clip("Tyres",1,(t,n)=>n*(.14f+.055f*Mathf.Sin(t*2*Mathf.PI*16)));
            boost=Clip("Boost intake",.54f,(t,n)=>n*.4f*Mathf.Sin(Mathf.PI*t/.54f)*Mathf.Exp(-3*t));
            impact=Clip("Body impact",.24f,(t,n)=>(.4f*n+.44f*Mathf.Sin(t*224))*Mathf.Exp(-18*t));
            land=Clip("Tyre contact",.19f,(t,n)=>(.2f*n+.42f*Mathf.Sin(t*290))*Mathf.Exp(-23*t));
            shift=Clip("Transmission",.10f,(t,n)=>.16f*n*Mathf.Exp(-55*t));
            motor.volume=tyre.volume=0; motor.Play();tyre.Play();
            StartCoroutine(LoadScore());
        }
        IEnumerator LoadScore()
        {
            yield return null;
            var clip=CreateMusicClip(12000);clips.Add(clip);music.clip=clip;music.volume=song;music.Play();
        }
        public void SetLevels(float effects,float musicGain){fx=effects;song=musicGain;if(music!=null)music.volume=song;}
        public void Tick(CoastalMotor car,bool running,float dt)
        {
            float speed=car==null?0:Mathf.Max(0,car.Speed);
            int next=Mathf.Clamp((int)(speed/8.5f),0,5);
            float rpm=.84f+(speed-next*8.5f)*.095f+next*.11f;
            motor.pitch=Mathf.Lerp(motor.pitch,rpm,1-Mathf.Exp(-9*dt));
            motor.volume=Mathf.MoveTowards(motor.volume,running?fx*(.19f+speed*.0045f):0,dt*2);
            tyre.volume=running && car!=null && car.Grounded?fx*(car.Drifting? 0.78f:Mathf.Min(.26f,speed*.006f)):0;
            events.volume=fx;
            if(!running || car==null){wasBoost=false;gear=0;return;}
            if(next>gear)events.PlayOneShot(shift);gear=next;
            if(car.Boosting && !wasBoost)events.PlayOneShot(boost);wasBoost=car.Boosting;
            if(car.LastLanding>landingTime){landingTime=car.LastLanding;events.PlayOneShot(land);}
            if(car.LastHit>impactTime){impactTime=car.LastHit;events.PlayOneShot(impact);}
        }
        void OnDestroy(){foreach(var clip in clips)if(clip!=null)Destroy(clip);}
        // Original score from this project’s playable-racing-foundation branch.
        private AudioClip CreateMusicClip(int sampleRate)
        {
            const float beatDuration = 0.6f;
            const float barDuration = beatDuration * 4;
            const int bars = 4;
            int sampleCount = Mathf.CeilToInt(sampleRate * barDuration * bars);
            float[] samples = new float[sampleCount];
            float[] roots = { 130.81f, 98f, 110f, 87.31f };
            int[][] chordNotes =
            {
                new[] { 0, 4, 7, 12 },
                new[] { 0, 4, 7, 12 },
                new[] { 0, 3, 7, 12 },
                new[] { 0, 4, 7, 12 }
            };
            int[][] melody =
            {
                new[] { 12, 16, 19, 23, 19, 16, 14, 16 },
                new[] { 19, 16, 14, 16, 12, 16, 19, 16 },
                new[] { 12, 15, 19, 22, 19, 15, 14, 15 },
                new[] { 17, 16, 14, 12, 14, 16, 19, 16 }
            };
            float[][] chordFrequencies = new float[bars][];
            float[][] melodyFrequencies = new float[bars][];
            for (int bar = 0; bar < bars; bar++)
            {
                chordFrequencies[bar] = new float[chordNotes[bar].Length];
                for (int note = 0; note < chordNotes[bar].Length; note++)
                    chordFrequencies[bar][note] = roots[bar] * Mathf.Pow(2, chordNotes[bar][note] / 12f);
                melodyFrequencies[bar] = new float[melody[bar].Length];
                for (int note = 0; note < melody[bar].Length; note++)
                    melodyFrequencies[bar][note] = roots[bar] * Mathf.Pow(2, melody[bar][note] / 12f);
            }
            uint noise = 0xC0FFEEu;
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                int bar = Mathf.Min(bars - 1, (int)(time / barDuration));
                float barTime = time - bar * barDuration;
                float beatTime = barTime % beatDuration;
                int beat = Mathf.Min(3, (int)(barTime / beatDuration));
                float eighthTime = barTime % (beatDuration * 0.5f);
                int eighth = Mathf.Min(7, (int)(barTime / (beatDuration * 0.5f)));
                float value = 0;

                for (int note = 0; note < chordFrequencies[bar].Length; note++)
                {
                    float frequency = chordFrequencies[bar][note];
                    float tone = Mathf.Sin(time * frequency * (2 * Mathf.PI))
                        + Mathf.Sin(time * frequency * 1.003f * (2 * Mathf.PI)) * 0.25f;
                    value += tone * 0.024f;
                }

                float bassFrequency = roots[bar] * 0.5f;
                float bassEnvelope = Mathf.Exp(-beatTime * 2.5f);
                value += Mathf.Sin(beatTime * bassFrequency * (2 * Mathf.PI)) * bassEnvelope * 0.13f;
                value += Mathf.Sin(beatTime * bassFrequency * 2 * (2 * Mathf.PI)) * bassEnvelope * 0.035f;

                float melodyFrequency = melodyFrequencies[bar][eighth];
                float melodyEnvelope = Mathf.Exp(-eighthTime * 7f);
                value += Mathf.Sin(eighthTime * melodyFrequency * (2 * Mathf.PI)) * melodyEnvelope * 0.10f;
                value += Mathf.Sin(eighthTime * melodyFrequency * 2 * (2 * Mathf.PI)) * melodyEnvelope * 0.035f;

                if (beat == 0 && beatTime < 0.22f)
                {
                    float kickEnvelope = Mathf.Exp(-beatTime * 21f);
                    float kickFrequency = 76f - beatTime * 120f;
                    value += Mathf.Sin(beatTime * kickFrequency * (2 * Mathf.PI)) * kickEnvelope * 0.22f;
                }
                if ((beat == 1 || beat == 3) && beatTime < 0.16f)
                {
                    noise = noise * 1664525u + 1013904223u;
                    float staticNoise = ((noise >> 8) / 8388608f) - 1f;
                    value += staticNoise * Mathf.Exp(-beatTime * 27f) * 0.095f;
                }
                if (eighth == 2 || eighth == 6)
                {
                    noise = noise * 1664525u + 1013904223u;
                    float staticNoise = ((noise >> 8) / 8388608f) - 1f;
                    value += staticNoise * Mathf.Exp(-eighthTime * 38f) * 0.018f;
                }
                float fadeIn = Mathf.Clamp01(i / (sampleRate * 0.02f));
                float fadeOut = Mathf.Clamp01((sampleCount - 1 - i) / (sampleRate * 0.02f));
                samples[i] = Mathf.Clamp(value * fadeIn * fadeOut, -0.8f, 0.8f);
            }

            AudioClip clip = AudioClip.Create("Speed Empire arcade synth", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

    }
}
