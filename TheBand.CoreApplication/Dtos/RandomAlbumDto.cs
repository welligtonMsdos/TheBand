namespace TheBand.CoreApplication.Dtos;

public record RandomAlbumDto(
    Guid Guid,
    string Format,
    string Artist,
    string Album,
    int Year,
    string Photo,
    long ListenCount);
