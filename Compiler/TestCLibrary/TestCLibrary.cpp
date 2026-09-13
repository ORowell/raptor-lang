// TestCLibrary.cpp : Defines the functions for the static library.
//

#include "pch.h"
#include "framework.h"

extern "C"
{
	int raiseToFifthPower(int a)
	{
		return a * a * a * a * a;
	}
}