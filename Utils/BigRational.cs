using System.Diagnostics.CodeAnalysis;
using System.Numerics;

public struct BigRational
	: IAdditionOperators<BigRational, BigRational, BigRational>
	, IMultiplyOperators<BigRational, BigRational, BigRational>
	, IDivisionOperators<BigRational, BigRational, BigRational>
	, ISubtractionOperators<BigRational, BigRational, BigRational>
	, IModulusOperators<BigRational, BigRational, BigRational>
	, IUnaryNegationOperators<BigRational, BigRational>
	, IUnaryPlusOperators<BigRational, BigRational>
	, IMultiplicativeIdentity<BigRational, BigRational>
	, IAdditiveIdentity<BigRational, BigRational>
	, IComparisonOperators<BigRational, BigRational, bool>
	, IDecrementOperators<BigRational>
	, IIncrementOperators<BigRational>
	, IEqualityOperators<BigRational, BigRational, bool>
	, IComparable<BigRational>
	, IEquatable<BigRational>
{
	public BigInteger Numerator { readonly get; private set; }
	public BigInteger Denominator { readonly get; private set; }

	public BigRational(BigInteger num, BigInteger den) => this = Create(num, den);

	public static BigRational Create(BigInteger num, BigInteger den)
	{
		ArgumentOutOfRangeException.ThrowIfZero(den);
		if (num.IsZero)
		{
			den = 1;
		}
		else
		{
			var gcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(num), BigInteger.Abs(den));
			if (!gcd.IsOne)
			{
				num /= gcd;
				den /= gcd;
			}
			if (den.Sign < 0)
			{
				num = -num;
				den = -den;
			}
		}
		return CreateUnchecked(num, den);
	}

	public static BigRational CreateUnchecked(BigInteger num, BigInteger den)
	{
		BigRational br = default;
		br.Numerator = num;
		br.Denominator = den;
		return br;
	}

	public readonly override string ToString()
	{
		if (Denominator == 1) return Numerator.ToString();
		return $"{Numerator}/{Denominator}";
	}

	public readonly bool IsInteger => Denominator.IsOne;
	public readonly bool IsZero => Numerator.IsZero;
	public readonly int Sign => Numerator.Sign;

	public static BigRational One => CreateUnchecked(1, 1);
	public static BigRational NegativeOne => CreateUnchecked(-1, 1);
	public static BigRational Zero => CreateUnchecked(0, 1);

	public static BigRational operator -(BigRational value) => CreateUnchecked(-value.Numerator, value.Denominator);
	public static BigRational operator +(BigRational value) => value;
	static BigRational IAdditiveIdentity<BigRational, BigRational>.AdditiveIdentity => Zero;
	static BigRational IMultiplicativeIdentity<BigRational, BigRational>.MultiplicativeIdentity => One;

	public readonly int CompareTo(BigRational other) => Sign.CompareTo(other.Sign) switch
	{
		0 => Equals(other) ? 0 : (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator),
		int x => x,
	};

	public readonly bool Equals(BigRational other) => Numerator == other.Numerator && Denominator == other.Denominator;
	public readonly override bool Equals([NotNullWhen(true)] object? obj) => obj is BigRational other && Equals(other);
	public readonly override int GetHashCode() => HashCode.Combine(Numerator, Denominator);

	public readonly BigRational Inverse() => Sign switch
	{
		0 => throw new DivideByZeroException(),
		< 0 => CreateUnchecked(-Denominator, -Numerator),
		> 0 => CreateUnchecked(Denominator, Numerator),
	};

	public static bool operator ==(BigRational left, BigRational right) => left.Equals(right);
	public static bool operator !=(BigRational left, BigRational right) => !left.Equals(right);
	public static bool operator <=(BigRational left, BigRational right) => left.CompareTo(right) <= 0;
	public static bool operator >=(BigRational left, BigRational right) => left.CompareTo(right) >= 0;
	public static bool operator <(BigRational left, BigRational right) => left.CompareTo(right) < 0;
	public static bool operator >(BigRational left, BigRational right) => left.CompareTo(right) > 0;

	public static BigRational operator ++(BigRational value) => CreateUnchecked(value.Numerator + value.Denominator, value.Denominator);
	public static BigRational operator --(BigRational value) => CreateUnchecked(value.Numerator - value.Denominator, value.Denominator);

	public static BigRational operator +(BigRational left, BigRational right)
	{
		if (left.Denominator == right.Denominator)
		{
			return Create(left.Numerator + right.Numerator, left.Denominator);
		}
		else
		{
			var denGcd = BigInteger.GreatestCommonDivisor(BigInteger.Abs(left.Denominator), BigInteger.Abs(right.Denominator));
			var lDenDiv = left.Denominator / denGcd;
			var rDenDiv = right.Denominator / denGcd;
			var den = left.Denominator > right.Denominator ? lDenDiv * right.Denominator : left.Denominator * rDenDiv;
			return Create(left.Numerator * rDenDiv + right.Numerator * lDenDiv, den);
		}
	}
	public static BigRational operator -(BigRational left, BigRational right) => left + -right;

	public static BigRational operator *(BigRational left, BigRational right)
	{
		if (left.IsZero || right.IsZero) return Zero;
		var lNum = left.Numerator;
		var lDen = left.Denominator;
		var rNum = right.Numerator;
		var rDen = right.Denominator;
		var gcd1 = BigInteger.GreatestCommonDivisor(BigInteger.Abs(lNum), BigInteger.Abs(rDen));
		if (!gcd1.IsOne)
		{
			lNum /= gcd1;
			rDen /= gcd1;
		}
		var gcd2 = BigInteger.GreatestCommonDivisor(BigInteger.Abs(rNum), BigInteger.Abs(lDen));
		if (!gcd2.IsOne)
		{
			rNum /= gcd2;
			lDen /= gcd2;
		}
		return CreateUnchecked(lNum * rNum, lDen * rDen);
	}
	public static BigRational operator /(BigRational left, BigRational right) => left * right.Inverse();

	public static BigRational operator %(BigRational left, BigRational right)
	{
		if (right.IsZero) return Zero;
		var lNum = left.Numerator * right.Denominator;
		var rNum = right.Numerator * left.Denominator;
		var den = left.Denominator * right.Denominator;
		var num = lNum % rNum;
		if (num == 0) return Zero;
		if (num.Sign != right.Sign) num += den;
		return new(num, den);
	}

	public static implicit operator BigRational(BigInteger value) => CreateUnchecked(value, 1);
	public static implicit operator BigRational(byte value) => (BigInteger)value;
	public static implicit operator BigRational(sbyte value) => (BigInteger)value;
	public static implicit operator BigRational(short value) => (BigInteger)value;
	public static implicit operator BigRational(ushort value) => (BigInteger)value;
	public static implicit operator BigRational(int value) => (BigInteger)value;
	public static implicit operator BigRational(uint value) => (BigInteger)value;
	public static implicit operator BigRational(nint value) => (BigInteger)value;
	public static implicit operator BigRational(nuint value) => (BigInteger)value;
	public static implicit operator BigRational(long value) => (BigInteger)value;
	public static implicit operator BigRational(ulong value) => (BigInteger)value;

	public readonly BigRational Pow(int power)
	{
		if (power == 0) return One;
		if (power < 0) return Pow(checked(-power)).Inverse();
		return CreateUnchecked(BigInteger.Pow(Numerator, power), BigInteger.Pow(Denominator, power));
	}
}
