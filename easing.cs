using System;

namespace L2750.General;

public abstract class EasingHandler
{
	public abstract double GetValueIn(double x);
	public abstract double GetValueOut(double x);
	public abstract double GetValueInOut(double x);
}


public class SineEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return 1 - Math.Cos((x * Math.PI) / 2);
	}

	public override double GetValueOut(double x)
	{
		return Math.Sin((x * Math.PI) / 2);
	}

	public override double GetValueInOut(double x)
	{
		return - (Math.Cos(Math.PI * x) - 1) / 2;
	}
}

public class QuadEasingHandler : EasingHandler
{
	const int power = 2;

	public override double GetValueIn(double x)
	{
		return PowerEasingHelper.GetValueIn(x,power);
	}

	public override double GetValueOut(double x)
	{
		return PowerEasingHelper.GetValueOut(x,power);
	}

	public override double GetValueInOut(double x)
	{
		return PowerEasingHelper.GetInOut(x,power);
	}
}

public class CubicEasingHandler : EasingHandler
{
	const int power = 3;

	public override double GetValueIn(double x)
	{
		return PowerEasingHelper.GetValueIn(x,power);
	}

	public override double GetValueOut(double x)
	{
		return PowerEasingHelper.GetValueOut(x,power);
	}

	public override double GetValueInOut(double x)
	{
		return PowerEasingHelper.GetInOut(x,power);
	}
}

public class QuartEasingHandler : EasingHandler
{
	const int power = 4;

	public override double GetValueIn(double x)
	{
		return PowerEasingHelper.GetValueIn(x,power);
	}

	public override double GetValueOut(double x)
	{
		return PowerEasingHelper.GetValueOut(x,power);
	}

	public override double GetValueInOut(double x)
	{
		return PowerEasingHelper.GetInOut(x,power);
	}
}

public class QuintEasingHandler : EasingHandler
{
	const int power = 5;

	public override double GetValueIn(double x)
	{
		return PowerEasingHelper.GetValueIn(x,power);
	}

	public override double GetValueOut(double x)
	{
		return PowerEasingHelper.GetValueOut(x,power);
	}

	public override double GetValueInOut(double x)
	{
		return PowerEasingHelper.GetInOut(x,power);
	}
}

public class ExpoEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return x == 0 ? 0 : Math.Pow(2,10 * x - 10); 
	}

	public override double GetValueOut(double x)
	{
		return x == 1 ? 1 : 1 - Math.Pow(2,-10 * x);
	}

	public override double GetValueInOut(double x)
	{
		return x == 0 ? 0 : x == 1 ? 1 : x < 0.5 ? Math.Pow(2,20 * x - 10) / 2 : (2 - Math.Pow(2,-20 * x + 10)) / 2;
	}
}

public class CircEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return 1 - Math.Sqrt(1 - Math.Pow(x,2));
	}

	public override double GetValueOut(double x)
	{
		return Math.Sqrt(1 - Math.Pow(x - 1,2));
	}

	public override double GetValueInOut(double x)
	{
		return x < 0.5 ? (1 - Math.Sqrt(1 - Math.Pow(2 * x,2))) / 2 : (Math.Sqrt(1 - Math.Pow(-2 * x + 2,2)) + 1) / 2;
	}
 
}

public class BackEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return 2.70158 * x * x * x - 1.70158 * x * x;
	}

	public override double GetValueOut(double x)
	{
		return 1 + 2.70158 * Math.Pow(x - 1,3) + 1.70158 * Math.Pow(x - 1,2);
	}

	public override double GetValueInOut(double x)
	{
		return x < 0.5 ? (Math.Pow(2 * x,2) * (7.189819 * x - 2.5949095)) / 2 : (Math.Pow(2 * x - 2,2) * (7.189819 * x - 4.5949095) + 2) / 2;
	}
}

public class ElasticEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return x == 0 ? 0 : x == 1 ? 1 : -Math.Pow(2,10 * x - 10) * Math.Sin((x * 10 - 10.75) * 2 * Math.PI / 3);
	}

	public override double GetValueOut(double x)
	{
		return x == 0 ? 0 : x == 1 ? 1 : Math.Pow(2,-10 * x) * Math.Sin((x * 10 - 0.75) * 2 * Math.PI / 3)+1;
	}

	public override double GetValueInOut(double x)
	{
		return x == 0 ? 0 : x == 1 ? 1 : x < 0.5 ? -(Math.Pow(2,20 * x - 10) * Math.Sin((x * 20 - 11.125) * 2 * Math.PI / 4.5)) / 2 : (Math.Pow(2,-20 * x + 10) * Math.Sin((x * 20 - 11.125) * 2 * Math.PI / 4.5)) / 2 + 1;
	}
}

public class BounceEasingHandler : EasingHandler
{
	public override double GetValueIn(double x)
	{
		return 1 - BounceOut(1 - x);
	}

	public override double GetValueOut(double x)
	{
		return BounceOut(x);
	}

	public override double GetValueInOut(double x)
	{
		return x < 0.5 ? (1 - BounceOut(1 - 2 * x)) / 2 : (1 + BounceOut(2 * x - 1)) / 2;
	}

	static double BounceOut(double x)
	{
		if (x < 1d / 2.75d)return 7.5625 * x * x;
		else if (x < 2d / 2.75d)return 7.5625 * (x -= 1.5d / 2.75d) * x + 0.75;
		else if(x < 2.5d / 2.75d)return 7.5625 * (x -= 2.25d / 2.75d) * x + 0.9375;
		else return 7.5625 * (x -= 2.625d / 2.75d) * x + 0.984375;
	}

}


public static class PowerEasingHelper
{
	public static double GetValueIn(double x,int power)
	{
		return Math.Pow(x,power);
	}

	public static double GetValueOut(double x,int power)
	{
		return 1 - Math.Pow(1 - x,power);
	}

	public static double GetInOut(double x,int power)
	{
		return x < 0.5 ? Math.Pow(2,power - 1) * Math.Pow(x,power) : 1 - Math.Pow(- 2 * x + 2,power) / 2;
	}
}
