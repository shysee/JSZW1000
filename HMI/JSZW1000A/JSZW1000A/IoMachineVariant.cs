namespace JSZW1000A
{
    internal enum IoMachineVariant
    {
        Jszw400,
        Jszw1000B
    }

    internal static class IoMachineVariantResolver
    {
        public static IoMachineVariant FromConfiguredMachine(float configuredMachine)
        {
            return configuredMachine <= 400
                ? IoMachineVariant.Jszw400
                : IoMachineVariant.Jszw1000B;
        }
    }
}
