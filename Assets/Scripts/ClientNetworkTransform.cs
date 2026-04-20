using Unity.Netcode.Components;

/// <summary>
/// Owner-authoritative NetworkTransform. The owning client drives position/rotation
/// and it replicates to the server and other clients.
/// </summary>
public class ClientNetworkTransform : NetworkTransform
{
    protected override bool OnIsServerAuthoritative()
    {
        return false;
    }
}
