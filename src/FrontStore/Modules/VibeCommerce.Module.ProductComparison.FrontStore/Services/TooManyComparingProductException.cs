using System;

namespace VibeCommerce.Module.ProductComparison.FrontStore.Services;

public class TooManyComparingProductException(int maxNumComparingProduct) : Exception
{
    public int MaxNumComparingProduct { get; private set; } = maxNumComparingProduct;
}
