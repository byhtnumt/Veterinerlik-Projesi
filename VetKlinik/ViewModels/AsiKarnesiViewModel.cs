using VetKlinik.Models;

namespace VetKlinik.ViewModels;

// Aşı karnesi parçası (_AsiKarnesi) hem üyede (salt okunur) hem hekimde (düzenlenebilir) kullanılır.
public record AsiKarnesiViewModel(EvcilHayvan Hayvan, bool Duzenlenebilir);
