public class PlayerDataScript
{
    public enum PLAYER_PROPERTY
    {
        HEALTH_POINT, STAMINA, OXYGEN, SPEED

    }

    public float currentExp = 0;
    public int[] spAllocation;//SP stand for skill point, used for storing the skill point allocation
    public int level, skillPoint;
    private float[] baseProperty;

   public PlayerDataScript()
    {
        baseProperty = new float[4];
        spAllocation = new int[4];
        baseProperty[(int)(PLAYER_PROPERTY.HEALTH_POINT)] = 100.0f;
        baseProperty[(int)(PLAYER_PROPERTY.STAMINA)] = 100.0f;
        baseProperty[(int)(PLAYER_PROPERTY.OXYGEN)] = 100.0f;
        baseProperty[(int)(PLAYER_PROPERTY.SPEED)] = 4;
    }

    public float GetHP()
    {
        return baseProperty[(int)(PLAYER_PROPERTY.HEALTH_POINT)] + spAllocation[(int)(PLAYER_PROPERTY.HEALTH_POINT)] * 20;
    }

    public float GetStamina()
    {
        return baseProperty[(int)(PLAYER_PROPERTY.STAMINA)] + spAllocation[(int)(PLAYER_PROPERTY.STAMINA)] * 20;
    }

    public float GetSpeed()
    {
        return baseProperty[(int)(PLAYER_PROPERTY.SPEED)] + spAllocation[(int)(PLAYER_PROPERTY.SPEED)] * 0.5f;
    }

    public float GetOxygen()
    {
        return baseProperty[(int)(PLAYER_PROPERTY.OXYGEN)] + spAllocation[(int)(PLAYER_PROPERTY.OXYGEN)] * 20;
    }

    public int RewardExp(float exp)
    {
        currentExp += exp;
        if (level < 5)
        {
            level += (int)currentExp / 100;
            currentExp %= 100;
        }
        else if(level < 10)
        {
            level += (int)currentExp / 200;
            currentExp %= 200;
        }
        else if(level < 16)
        {
            level += (int)currentExp / 300;
            currentExp %= 300;
        }
        return level;
    }

    public bool SetSP(int sp, PLAYER_PROPERTY p)
    {
        if(sp <0 || sp > 5) return false;

        spAllocation[(int)(p)] = sp;
        return true;
    }
}
