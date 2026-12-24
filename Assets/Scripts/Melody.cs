using UnityEngine;
using System.Collections.Generic;
namespace VanGioi
{
    // Tạo nhạc nền và hiệu ứng âm thanh bằng sóng tổng hợp tại runtime.
    public sealed class Melody
    {
        readonly AudioSource bed,fx;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        const int Hz=24000;
        public Melody(GameObject go)
        {
            // Tạo hai AudioSource: một cho nhạc nền, một cho hiệu ứng.
            bed=go.AddComponent<AudioSource>();fx=go.AddComponent<AudioSource>();
            clips.Add("click",Tone(790,.12f));clips.Add("cut",Tone(420,.22f,.8f,1));
            clips.Add("hurt",Tone(125,.26f,.5f,.8f));clips.Add("get",Tone(1108,.48f));
            clips.Add("level",Tone(587,1.35f));clips.Add("focus",Tone(440,.8f));
            clips.Add("blade",Tone(920,.44f,.23f,.26f));clips.Add("heal",Tone(660,.62f));
            clips.Add("dash",Tone(330,.3f,.9f,.5f));clips.Add("block",Tone(300,.41f));
            clips.Add("storm",Tone(88,1,.5f,.86f));clips.Add("summon",Tone(130,1));
            clips.Add("power",Tone(220,.8f,.5f,.8f));clips.Add("win",Tone(440,1.2f));
            int[] notes={50,57,62,64,69,67,64,62,57,55,57,62,60,57,55,52,53,60,65,69,72,69,65,62,55,62,67,69,67,62,57,55};
            int beat=Hz*2/3;var song=new float[beat*notes.Length];
            for(int n=0;n<notes.Length;n++){
                float f=440*Mathf.Pow(2,(notes[n]-69)/12f);
                for(int j=0;j<beat*5;j++){
                    float t=j/(float)Hz,a=2*Mathf.PI*t*f;
                    float env=(1-Mathf.Exp(-t*94))*Mathf.Exp(-2.4f*t);
                    float sample=(Mathf.Sin(a)+.28f*Mathf.Sin(a*2.002f)+.1f*Mathf.Sin(a*3))*env*.22f;
                    if(n%4==0)sample+=Mathf.Sin(a*.25f)*Mathf.Sin(Mathf.PI*t/3.34f)*.08f;
                    song[(n*beat+j)%song.Length]+=sample;
                }
            }
            bed.clip=Clip(song);bed.loop=true;bed.Play();
        }
        static AudioClip Clip(float[] samples){
            var clip=AudioClip.Create("Linh âm",samples.Length,1,Hz,false);
            clip.SetData(samples,0);return clip;
        }
        static AudioClip Tone(float freq,float length,float noise=0,float pitch=0){
            // Tổng hợp một tiếng vang có envelope giảm dần và nhiễu tùy chọn.
            var samples=new float[(int)(Hz*length)];float phase=0,low=0;
            for(int i=0;i<samples.Length;i++){
                float t=(float)i/samples.Length;
                phase+=2*Mathf.PI*freq*(1-t*pitch)/Hz;
                low=.58f*low+.42f*Random.Range(-1f,1f);
                float note=.42f*Mathf.Sin(phase)+.16f*Mathf.Sin(phase*1.5f);
                samples[i]=Mathf.Lerp(note,low,noise)*Mathf.Min(1,t*30)*Mathf.Exp(-5*t);
            }
            return Clip(samples);
        }
        public void Mix(bool yes){bed.volume=yes?.22f:0;fx.volume=yes?.65f:0;}
        public void Play(string id){if(clips.TryGetValue(id,out var clip))fx.PlayOneShot(clip);}
    }
}
