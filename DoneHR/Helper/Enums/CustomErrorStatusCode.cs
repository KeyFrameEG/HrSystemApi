namespace Helper.Enums
{
    /// <summary>
    /// The envelope's statusCode on a refused request. Each name is also the SharedResource key
    /// of the general message for that case.
    /// </summary>
    public enum CustomErrorStatusCode
    {
        InternalServerError = 1,
        NotFoundEntity = 2,
        InputValidationError = 3,
        BusinessConflict = 4,
        NotAuthenticated = 5,
        Forbidden = 6,
    }
}
