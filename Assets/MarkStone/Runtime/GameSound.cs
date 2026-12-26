using System.Collections.Generic;
using UnityEngine;

namespace MarkStone
{
    public sealed class GameSound
    {
        readonly AudioSource source, ambient;
        readonly Dictionary<string,AudioClip> layers = new Dictionary<string,AudioClip>();
        public float Volume { get => source.volume; set { source.volume=Mathf.Clamp01(value);ambient.volume=source.volume*.32f; } }
        readonly Dictionary<(int,int),AudioClip> tones=new Dictionary<(int,int),AudioClip>();
        public GameSound(GameObject root)
        { source=root.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;
            ambient=root.AddComponent<AudioSource>();ambient.playOnAwake=false;ambient.spatialBlend=0;ambient.loop=true;Volume=.81f; }
        public void Ambient(string biome)
        {
            if(!layers.TryGetValue(biome,out var clip))
            {
                const int rate=11025,seconds=8;
                int count=rate*seconds;var data=new float[count];var raw=new float[count];var random=new System.Random(8674);
                for(int i=0;i<count;i++)raw[i]=(float)random.NextDouble()*2-1;
                bool shore=biome=="coast"||biome=="dock", indoor=biome=="prison"||biome=="lab"||biome=="tunnel";
                float filtered=0;
                for(int i=-16384;i<count;i++)
                {
                    int k=(i+count)%count;float t=(float)k/rate;
                    filtered=Mathf.Lerp(filtered,raw[k],indoor? .015f:.074f);
                    if(i<0)continue;
                    float wash=.65f+.25f*Mathf.Sin(t*(shore?Mathf.PI:Mathf.PI*.5f));
                    data[k]=filtered*(shore? .43f:indoor? .17f:.29f)*wash+(indoor? .017f*Mathf.Sin(t*2*Mathf.PI*57):0);
                }
                clip=AudioClip.Create("Procedural ambient / "+biome,count,1,rate,false);clip.SetData(data,0);layers.Add(biome,clip);
            }
            ambient.clip=clip;ambient.Play();
        }
        public void StopAmbient(){ambient.Stop();ambient.clip=null;}
        public void Tap(float seconds,float hz,float volume)
        {
            var key=(Mathf.RoundToInt(seconds*1000),Mathf.RoundToInt(hz));
            if(!tones.TryGetValue(key,out var clip))
            {
                const int sampleRate=22050; int samples=Mathf.Max(12,Mathf.CeilToInt(seconds*sampleRate));
                var data=new float[samples];var rnd=new System.Random(key.Item1+key.Item2*17);
                for(int i=0;i<samples;i++)
                {
                    float t=(float)i/sampleRate,shape=Mathf.Min(1,t/.003f)*Mathf.Exp(-t*5/seconds);
                    data[i]=shape*(Mathf.Sin(t*hz*6.283185f)*.55f+((float)rnd.NextDouble()-.5f)*.73f);
                }
                clip=AudioClip.Create("Original game cue",samples,1,sampleRate,false);clip.SetData(data,0);tones.Add(key,clip);
            }
            source.PlayOneShot(clip,Mathf.Clamp01(volume));
        }
        // Layered gunshot: sharp crack, low thump and a short echoing tail.
        public void Shot(string kind,float volume=.5f)
        {
            if(!layers.TryGetValue("shot "+kind,out var clip))
            {
                const int rate=22050;
                bool quiet=kind=="pistol",heavy=kind=="shotgun"||kind=="sniper";
                float length=quiet?.16f:heavy?.7f:.34f;
                var data=new float[Mathf.CeilToInt(length*rate)];var rnd=new System.Random(kind.Length*131+kind[0]);
                float low=0;
                for(int i=0;i<data.Length;i++)
                {
                    float t=(float)i/rate,noise=(float)rnd.NextDouble()*2-1;
                    low=Mathf.Lerp(low,noise,quiet?.12f:.22f);
                    float crack=noise*Mathf.Exp(-t*(quiet?90f:55f))*(quiet?.25f:.8f);
                    float thump=Mathf.Sin(t*6.283185f*(heavy?62f:95f))*Mathf.Exp(-t*26f)*(quiet?.3f:.7f);
                    float tail=low*Mathf.Exp(-t*5f/length)*(quiet?.35f:.75f);
                    data[i]=Mathf.Clamp(crack+thump+tail,-1,1)*Mathf.Min(1,(data.Length-i)/400f);
                }
                clip=AudioClip.Create("Gunshot "+kind,data.Length,1,rate,false);clip.SetData(data,0);layers.Add("shot "+kind,clip);
            }
            source.PlayOneShot(clip,Mathf.Clamp01(volume));
        }
        public void Release(){foreach(var clip in tones.Values) if(clip)Object.Destroy(clip);tones.Clear();foreach(var clip in layers.Values)if(clip)Object.Destroy(clip);layers.Clear();}
    }
}
