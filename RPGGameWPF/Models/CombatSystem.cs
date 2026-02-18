using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RPGGameWPF.Models
{
	internal class CombatSystem
	{

		public static int DealDemage(int attackerAttack, int defenderDefense, Random rnd, out bool crit)
		{
			crit = rnd.NextDouble() < 0.12;
			int baseDmg = Math.Max(1, attackerAttack - defenderDefense);
			int variance = rnd.Next(-1, 3);
			int dmg = Math.Max(1, baseDmg + variance);

			if (crit) dmg *= 2;
			return dmg;


		}
	}
}
