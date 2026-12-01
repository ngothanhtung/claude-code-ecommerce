using System;
using System.Collections.Generic;
using System.Text;
using SimplCommerce.Module.PaymentCashfree.ViewModels;

namespace SimplCommerce.Module.PaymentCashfree.FrontStore.ViewModels
{
    public class CashfreeResponse
    {
        public string OrderId { get; set; }

        public string OrderAmount { get; set; }

        public string ReferenceId { get; set; }

        public string TxStatus { get; set; }

        public string PaymentMode { get; set; }

        public string TxMsg { get; set; }

        public string TxTime { get; set; }

        public string Signature { get; set; }
    }
}
