<p align="center">
  <img width="210" height="210" alt="LogoPrepOrder" src="https://github.com/user-attachments/assets/2bb8f6a8-58e9-45de-afb2-9d5da2ca86b1" />
</p>

# Mousquetaire — Prep'Order

Il s'agit d'une application de gestion des préparations de commande pour la base logistique Intermarché d'Heudebouville.
Projet BTS SIO SLAM (AP2).

## Présentation

Application client/serveur en C# (fenêtre MDI) reliée à une base de donnée SQL Server.
Elle permet de suivre une commande depuis sa création jusqu'à sa préparation.

## Visuelle de l'application

## Page de connexion :
<img width="959" height="503" alt="image" src="https://github.com/user-attachments/assets/9fe715ce-2363-433a-b3af-9b61e97930b0" />

## Page d'accueil (Responsable) :
<img width="957" height="503" alt="image" src="https://github.com/user-attachments/assets/2768992c-69bb-4e6b-9f50-427e754174fb" />

## Page de suivi des commandes (Responsable) :
<img width="958" height="503" alt="image" src="https://github.com/user-attachments/assets/713a53a5-5d1a-4c5b-8b77-2f7eaeb3d216" />

## Page d'importation des données CSV (Responsable) :
<img width="959" height="503" alt="image" src="https://github.com/user-attachments/assets/0ca5d6d2-384b-49d7-bf4f-60924c1b40db" />

## Confirmation des données ajouter en BDD (Responsable) :
<img width="959" height="501" alt="image" src="https://github.com/user-attachments/assets/e055a007-ae72-41e9-aabf-7438182fb735" />

## Page de gestion des utilisateurs (Responsable) :
<img width="959" height="502" alt="image" src="https://github.com/user-attachments/assets/9858888a-5924-4d59-b723-551f004038a5" />

## Ajout et modification des informations utilisateurs (Responsable) :
<img width="959" height="500" alt="image" src="https://github.com/user-attachments/assets/0d91080d-a76b-4b5a-945e-b92a190d32ae" />

## Page d'accueil (Cariste) :
<img width="959" height="503" alt="image" src="https://github.com/user-attachments/assets/110c5e13-f739-46c1-9cd6-0a7ff2f60644" />

## Page des demandes de palettes (Cariste) :
<img width="958" height="502" alt="image" src="https://github.com/user-attachments/assets/9651156a-65cb-4c5c-b553-abb4b4754b9a" />

## Page d'accueil (Preparateur) :
<img width="959" height="508" alt="image" src="https://github.com/user-attachments/assets/a8c7c205-ec02-4f79-8213-16ec6a677f15" />

## Page des commandes du préparateur :
<img width="959" height="503" alt="image" src="https://github.com/user-attachments/assets/f923ea72-b478-49e7-9f14-5b76a14f7178" />

# Comptes pour tester :

<div align="center">

| Identifiant | Mot de passe |
|---|---|
| resp | Resp@2026! |
| cariste | Cariste@2026! |
| prep_sec | PrepSec@2026! |

</div>

## Modules

<div align="center">

| Module | Rôle |
|---|---|
| Responsable | Gestion des commandes et suivi de l'activité |
| Cariste | Gestion des déplacements et du stock en entrepôt |
| Préparateur | Préparation des commandes |

</div>

## Technologies

- C# (Visual Studio, WPF, interface MDI)
- SQL Server
- Procédures stockées et triggers
- GitHub, Trello

## Prérequis

- Windows
- Visual Studio (charge de travail « Développement .NET Desktop »)
- SQL Server (ou SQL Server Express) et SSMS

## Installation

1. Télécharger la base de données avec son jeu d'essai : <a href="https://github.com/romaincaniaux-code/Mousquetaire/releases/download/realease_0.1/BDD.PREPORDER.avec.jeux.de.teste.sql">BDD_PrepOrder.sql</a>

2. Exécuter le script SQL dans SSMS (tables, procédures stockées, triggers, jeu d'essai).
   
3. Cloner le dépôt :

```bash
git clone https://github.com/romaincaniaux-code/Mousquetaire.git
```

4. Configurer la chaîne de connexion à SQL Server dans le projet (adapter le nom du serveur à votre machine).
   
5. Ouvrir `Mousquetaire.slnx` dans Visual Studio, puis lancer avec `F5`.

## Base de données

- Toutes les requêtes passent par des procédures stockées.
- Des triggers assurent la cohérence des données.
- Chaque développeur travaille avec sa base locale et un jeu d'essai commun.

## Organisation

- Équipe de 2 : Alexis (développeur) ainsi que moi même (Chef de projet)
- Suivi des tâches : Trello (cartes + diagramme de Gantt)
- Git : une branche par carte (`feature/NomDeLaCarte`), fusion dans `develop`.

## Livrables

- Base SQL Server
- Maquette
- Dépôt GitHub
- Trello + Gantt
- README

Livraison : 16/12/2026 à 23h00.

## Auteurs

- <a href="https://github.com/romaincaniaux-code">CANIAUX Romain</a>
- <a href="https://github.com/AlexisAlagille">ALAGILLE Alexis</a>
