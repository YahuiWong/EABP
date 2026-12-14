namespace E.ABP.Modules.GdprManagement;

/// <summary>
/// GDPR request type: Export (Art.15 Right of Access) or Erasure (Art.17 Right to Erasure).
/// </summary>
public enum DataRequestType
{
    Export,
    Erasure
}
