// Shared vertical CRT collapse for glass and all text printed on it.
float SignalCRTPower(float centeredY,float power)
{
    return smoothstep(0,.24,power)*smoothstep(0,.08,power-abs(centeredY)*1.5);
}
