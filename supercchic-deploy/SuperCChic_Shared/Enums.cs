namespace SuperCChic_Shared;

// Énumérations partagées entre le serveur et toutes les applications clientes

public enum Language
{
    Francais,
    Anglais
}

public enum ModePaiement
{
    Comptant,
    CarteDeCredit,
    CarteDebit
}

public enum EtatTransaction
{
    EnCours,
    Payee,
    Annulee
}

public enum RoleUtilisateur
{
    Admin,
    Gerant,
    Caissier
}

public enum TypeRapport
{
    Journalier,
    Hebdomadaire,
    Mensuel,
    Annuel
}

// États de la borne libre-service (machine à états)
public enum EtatBorne
{
    Accueil,
    Scan,
    Paiement,
    Bloque
}
