#nullable disable
using System.Collections.Generic;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class GenericsModule
{
	public static bool ListsAreEqual(List<double> list1, List<double> list2)
	{
		bool theListsAreEqual = true;
		checked
		{
			if (list1.Count != list2.Count)
			{
				theListsAreEqual = false;
			}
			else
			{
				int num = list1.Count - 1;
				for (int i = 0; i <= num; i++)
				{
					if (list1[i] != list2[i])
					{
						theListsAreEqual = false;
						break;
					}
				}
			}
			return theListsAreEqual;
		}
	}
}
