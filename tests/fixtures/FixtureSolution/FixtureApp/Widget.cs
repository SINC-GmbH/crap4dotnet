namespace FixtureApp;

public class Widget
{
    public int TrivialMethod()
    {
        return 1;
    }

    public int SingleIfMethod(int value)
    {
        if (value > 0)
        {
            return value;
        }

        return -value;
    }

    public int Overload(int value)
    {
        return value * 2;
    }

    public int Overload(int value, int multiplier)
    {
        if (multiplier > 1)
        {
            return value * multiplier;
        }

        return value;
    }

    public int TrivialAutoProperty { get; set; }

    private int _branchingBackingField;

    public int BranchingProperty
    {
        get
        {
            if (_branchingBackingField > 0)
            {
                return _branchingBackingField;
            }

            return 0;
        }
        set { _branchingBackingField = value; }
    }
}
