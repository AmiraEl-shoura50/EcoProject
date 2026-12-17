namespace ECommerce.Application.Common;

// بيتعمل في طبقة الـ Infrastructure لما صف يتعدّل من مكان تاني قبل ما نحفظ
public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message, Exception? inner = null) : base(message, inner) { }
}