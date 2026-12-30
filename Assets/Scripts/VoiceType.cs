namespace FightFace
{
    /// <summary>
    /// Los 5 tipos de voces / gritos de batalla para cada luchador:
    /// 1. Attack: Grito de ataque al golpear fuerte o finalizar un combo ("Â¡Toma!", "Â¡Muere!").
    /// 2. Special: Grito especial al ejecutar el Hadouken / Super Embestida ("Â¡Hadouken!", "Â¡Fuego!").
    /// 3. Hurt: Quejido o queja de dolor al recibir daÃ±o o stun ("Â¡Ayyy!", "Â¡Ouch!", "Â¡Mi cara!").
    /// 4. Victory: Frase o risa de victoria al noquear al oponente ("Â¡Soy el mejor!", "Â¡Victoria!").
    /// 5. KO: Grito agÃ³nico o queja dramÃ¡tica de derrota ("Â¡Nooooo!", "Â¡Maldita sea!").
    /// </summary>
    public enum VoiceType
    {
        Attack,
        Special,
        Hurt,
        Victory,
        KO,
        Intro,
        Outro
    }
}
