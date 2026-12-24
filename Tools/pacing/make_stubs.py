"""把離線檢查用的 Unity 替身，換成會真的計算的版本（Mathf、Random、Vector2Int）。"""
import re, sys
src, out = sys.argv[1], sys.argv[2]
L = open(src, encoding='utf-8').read().split('\n')
REAL = {
 'public static class Mathf': '''public static class Mathf { public const float Deg2Rad=0.0174533f, Rad2Deg=57.29578f, PI=3.14159265f, Infinity=float.PositiveInfinity;
 public static float Exp(float f){return (float)System.Math.Exp(f);} public static float Pow(float a,float b){return (float)System.Math.Pow(a,b);} public static float Clamp01(float v){return v<0?0:v>1?1:v;} public static float Repeat(float t,float l){return t-(float)System.Math.Floor(t/l)*l;}
 public static float Clamp(float v,float a,float b){return v<a?a:v>b?b:v;} public static int Clamp(int v,int a,int b){return v<a?a:v>b?b:v;} public static int Max(int a,int b){return a>b?a:b;} public static float Max(float a,float b){return a>b?a:b;} public static int Min(int a,int b){return a<b?a:b;} public static float Min(float a,float b){return a<b?a:b;}
 public static float Abs(float a){return System.Math.Abs(a);} public static int Abs(int a){return System.Math.Abs(a);} public static float DeltaAngle(float a,float b){return b-a;} public static float Sign(float a){return a<0?-1:1;} public static int FloorToInt(float f){return (int)System.Math.Floor(f);} public static int CeilToInt(float f){return (int)System.Math.Ceiling(f);} public static int RoundToInt(float f){return (int)System.Math.Round(f);}
 public static float MoveTowards(float a,float b,float d){return System.Math.Abs(b-a)<=d?b:a+System.Math.Sign(b-a)*d;} public static float Lerp(float a,float b,float t){return a+(b-a)*Clamp01(t);} public static float Round(float f){return (float)System.Math.Round(f);} public static float Sin(float f){return (float)System.Math.Sin(f);} public static float Cos(float f){return (float)System.Math.Cos(f);} public static float Tan(float f){return (float)System.Math.Tan(f);} public static float Sqrt(float f){return (float)System.Math.Sqrt(f);}
 public static float Ceil(float f){return (float)System.Math.Ceiling(f);} public static float PerlinNoise(float x,float y){return 0.5f;} public static float SmoothStep(float a,float b,float t){t=Clamp01(t);t=t*t*(3-2*t);return a+(b-a)*t;} public static float InverseLerp(float a,float b,float v){return Clamp01((v-a)/(b-a));} public static bool Approximately(float a,float b){return System.Math.Abs(a-b)<1e-5f;} }''',
 'public static class Random': '''public static class Random { public static System.Random R=new System.Random(1); public static float value{get{return (float)R.NextDouble();}} public static Vector2 insideUnitCircle; public static float Range(float a,float b){return a+(b-a)*value;} public static int Range(int a,int b){return b<=a?a:R.Next(a,b);} }''',
 'public struct Vector2Int': '''public struct Vector2Int { public int sqrMagnitude{get{return x*x+y*y;}} public static Vector2Int left=new Vector2Int(-1,0),right=new Vector2Int(1,0),up=new Vector2Int(0,1),down=new Vector2Int(0,-1); public int x,y; public Vector2Int(int a,int b){x=a;y=b;} public static Vector2Int operator+(Vector2Int a,Vector2Int b){return new Vector2Int(a.x+b.x,a.y+b.y);} public static Vector2Int operator-(Vector2Int a,Vector2Int b){return new Vector2Int(a.x-b.x,a.y-b.y);} public static bool operator==(Vector2Int a,Vector2Int b){return a.x==b.x&&a.y==b.y;} public static bool operator!=(Vector2Int a,Vector2Int b){return !(a==b);} public override bool Equals(object o){return o is Vector2Int&&(Vector2Int)o==this;} public override int GetHashCode(){return x*7919+y;} }''',
}
done = set()
for i, l in enumerate(L):
    for k, v in REAL.items():
        if l.startswith(k + ' ') and k not in done: L[i] = v; done.add(k)
assert len(done) == len(REAL), done
open(out, 'w', encoding='utf-8').write('\n'.join(L))
