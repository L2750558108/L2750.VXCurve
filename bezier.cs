using System;
using System.Collections.Generic;

namespace L2750.General
{
	public static class Bezier
	{
		public static List<Vector2Double> GetPoints(List<Vector2Double> controlPoints,int outputPointCount)
		{
			int c_count = controlPoints.Count;
			var res = new List<Vector2Double>();
			double n = 1;
			double yang = c_count-1;
			for(int i = 1;i <= yang;i++)
			{
				n *= i;
			}
			for(int i = 0;i < outputPointCount + 1;i++)
			{
				var p = new Vector2Double();
				double t = (double)i / (double)outputPointCount;
				double s = 1 - t;
				for(int j = 0;j < c_count;j++)
				{
					double m = 1;
					for(int k = 1;k <= j;k++)
					{
						m *= k;
					}
					double mn = 1;
					for(int k = 1;k <= yang - j;k++)
					{
						mn *= k;
					}
					double p1 = Math.Pow(s,c_count - j - 1);
					double p2 = Math.Pow(t,j);
					p.X+=n / (m * mn) * controlPoints[j].X * p1 * p2;
					p.Y+=n / (m * mn) * controlPoints[j].Y * p1 * p2;
				}
				res.Add(p);
			}
			return res;
		}
	}
}