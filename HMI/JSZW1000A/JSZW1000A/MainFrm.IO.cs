namespace JSZW1000A
{
    public partial class MainFrm
    {
        private readonly Dictionary<string, int> ioReadHandles = new(StringComparer.Ordinal);

        public string LastIoReadError { get; private set; } = string.Empty;

        public bool TryReadIoBool(string symbol, out bool value)
        {
            value = false;
            if (!AdsConn)
                return false;

            try
            {
                int handle = GetIoReadHandle(symbol);
                value = (bool)adsClient.ReadAny(handle, typeof(bool));
                return true;
            }
            catch (Exception ex)
            {
                LastIoReadError = ex.Message;
                return false;
            }
        }

        public bool TryReadIoInt16(string symbol, out short value)
        {
            string qualifiedSymbol = symbol.StartsWith("GVL_IO.", StringComparison.Ordinal)
                ? symbol
                : $"GVL_IO.{symbol}";

            return TryReadInt16(qualifiedSymbol, out value);
        }

        public bool TryReadPlcInt16(string symbol, out short value)
        {
            return TryReadInt16(symbol, out value);
        }

        private bool TryReadInt16(string symbol, out short value)
        {
            value = 0;
            if (!AdsConn)
                return false;

            try
            {
                int handle = GetReadHandle(symbol);
                value = (short)adsClient.ReadAny(handle, typeof(short));
                return true;
            }
            catch (Exception ex)
            {
                LastIoReadError = ex.Message;
                return false;
            }
        }

        private int GetIoReadHandle(string symbol)
        {
            string qualifiedSymbol = symbol.StartsWith("GVL_IO.", StringComparison.Ordinal)
                ? symbol
                : $"GVL_IO.{symbol}";

            return GetReadHandle(qualifiedSymbol);
        }

        private int GetReadHandle(string symbol)
        {
            if (ioReadHandles.TryGetValue(symbol, out int handle))
                return handle;

            handle = adsClient.CreateVariableHandle(symbol);
            ioReadHandles.Add(symbol, handle);
            return handle;
        }

        private void ReleaseIoReadHandles()
        {
            if (adsClient == null)
            {
                ioReadHandles.Clear();
                return;
            }

            foreach (int handle in ioReadHandles.Values)
            {
                try
                {
                    adsClient.DeleteVariableHandle(handle);
                }
                catch (Exception ex)
                {
                    LastIoReadError = ex.Message;
                }
            }

            ioReadHandles.Clear();
        }
    }
}
