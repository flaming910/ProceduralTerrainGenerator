
public static class MathHelper
{
    public static float Jitter(float value, float range)
    {
        return value + UnityEngine.Random.Range(-range, range);
    }
    
    public static float Average2(float a, float b)
    {
        return (a + b) / 2f;
    }

    public static float Average3(float a, float b, float c)
    {
        return (a + b + c) / 3f;
    }
    
    public static float Average4(float a, float b, float c, float d)
    {
        return (a + b + c + d) / 4f;
    }
}
