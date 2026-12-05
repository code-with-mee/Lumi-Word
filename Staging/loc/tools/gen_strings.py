# Generates Staging/loc/strings.json. Rows: (en, fr, es, km). NB = no-break space for French punctuation.
import json, sys
NB = " "

ROWS = [
# ---- Splash [01]
("Light up the night, one word at a time", "Illumine la nuit, un mot à la fois", "Ilumina la noche, palabra a palabra", "បំភ្លឺរាត្រី ម្ដងមួយពាក្យ"),
("Loading word packs…", "Chargement des mots…", "Cargando palabras…", "កំពុងផ្ទុកកញ្ចប់ពាក្យ…"),
("Couldn't load the word packs.", "Impossible de charger les mots.", "No se pudieron cargar las palabras.", "មិនអាចផ្ទុកកញ្ចប់ពាក្យបានទេ។"),
("Ready!", f"Prêt{NB}!", "¡Listo!", "រួចរាល់!"),
("Try again", "Réessayer", "Reintentar", "សាកម្ដងទៀត"),

# ---- Home [04]
("Star map", "Carte des étoiles", "Mapa estelar", "ផែនទីផ្កាយ"),
("Daily gift", "Cadeau du jour", "Regalo diario", "កាដូប្រចាំថ្ងៃ"),
("Trophies", "Trophées", "Trofeos", "ពានរង្វាន់"),
("Shop", "Boutique", "Tienda", "ហាង"),
("Rewards shop", "Boutique de récompenses", "Tienda de premios", "ហាងរង្វាន់"),
("Coming soon", "Bientôt", "Muy pronto", "ឆាប់ៗនេះ"),
("{0} · coming soon", "{0} · bientôt", "{0} · muy pronto", "{0} · ឆាប់ៗនេះ"),
("Leave Lumi Words?", f"Quitter Lumi Words{NB}?", "¿Salir de Lumi Words?", "ចាកចេញពី Lumi Words?"),
("Your progress is saved. Lumi will keep your stars lit until you come back.",
 "Ta progression est sauvegardée. Lumi garde tes étoiles allumées jusqu'à ton retour.",
 "Tu progreso está guardado. Lumi mantendrá tus estrellas encendidas hasta que vuelvas.",
 "វឌ្ឍនភាពរបស់អ្នកត្រូវបានរក្សាទុក។ Lumi នឹងរក្សាផ្កាយរបស់អ្នកឱ្យភ្លឺ រហូតដល់អ្នកត្រឡប់មកវិញ។"),
("Keep playing", "Continuer", "Seguir jugando", "លេងបន្ត"),
("Exit game", "Quitter", "Salir", "ចាកចេញ"),
("RANK {0} · {1}", "RANG {0} · {1}", "RANGO {0} · {1}", "កម្រិត {0} · {1}"),
("RANK {0} · {1} · LOCKED", "RANG {0} · {1} · VERROUILLÉ", "RANGO {0} · {1} · BLOQUEADO", "កម្រិត {0} · {1} · ជាប់សោ"),
("No words for '{0}' yet.", f"Pas encore de mots pour «{NB}{{0}}{NB}».", "Aún no hay palabras para «{0}».", "មិនទាន់មានពាក្យសម្រាប់ '{0}' នៅឡើយទេ។"),
("More coming", "Bientôt plus", "Pronto habrá más", "នឹងមានបន្ថែម"),
("{0} of {1}", "{0} sur {1}", "{0} de {1}", "{0}/{1}"),
("Every star is lit. More words are coming soon!", f"Toutes les étoiles brillent. D'autres mots arrivent bientôt{NB}!", "Todas las estrellas brillan. ¡Pronto habrá más palabras!", "ផ្កាយទាំងអស់បានភ្លឺហើយ។ ពាក្យថ្មីៗនឹងមកដល់ឆាប់ៗនេះ!"),
("Word {0} of {1}", "Mot {0} sur {1}", "Palabra {0} de {1}", "ពាក្យទី {0}/{1}"),
("1 word left in the final rank", "Plus qu'1 mot dans le dernier rang", "Queda 1 palabra en el último rango", "នៅសល់ 1 ពាក្យទៀតក្នុងកម្រិតចុងក្រោយ"),
("{0} words left in the final rank", "Plus que {0} mots dans le dernier rang", "Quedan {0} palabras en el último rango", "នៅសល់ {0} ពាក្យទៀតក្នុងកម្រិតចុងក្រោយ"),
("1 word until you reach", "Encore 1 mot pour devenir", "1 palabra más para ser", "នៅ 1 ពាក្យទៀត ដើម្បីឡើងដល់"),
("{0} words until you reach", "Encore {0} mots pour devenir", "{0} palabras más para ser", "នៅ {0} ពាក្យទៀត ដើម្បីឡើងដល់"),
("Play word {0}", "Jouer le mot {0}", "Jugar palabra {0}", "លេងពាក្យទី {0}"),
("More words are coming soon", "D'autres mots arrivent bientôt", "Pronto habrá más palabras", "ពាក្យថ្មីៗនឹងមកដល់ឆាប់ៗនេះ"),

# ---- Ranks (Lumi.Gameplay.Ranks names; use Loc.Rank(n))
("Stargazer", "Rêveur d'étoiles", "Soñador de estrellas", "អ្នកសម្លឹងផ្កាយ"),
("Moonwatcher", "Veilleur de lune", "Vigía de la luna", "អ្នកយាមព្រះចន្ទ"),
("Comet Chaser", "Chasseur de comètes", "Cazador de cometas", "អ្នកដេញផ្កាយដុះកន្ទុយ"),
("Star Weaver", "Tisseur d'étoiles", "Tejedor de estrellas", "អ្នកត្បាញផ្កាយ"),
("Nebula Keeper", "Gardien des nébuleuses", "Guardián de nebulosas", "អ្នកថែរក្សាពពកផ្កាយ"),
("Constellation Maker", "Bâtisseur de constellations", "Creador de constelaciones", "អ្នកបង្កើតក្រុមផ្កាយ"),
("Galaxy Guide", "Guide des galaxies", "Guía de galaxias", "មគ្គុទ្ទេសក៍កាឡាក់ស៊ី"),
("Lumi Legend", "Légende de Lumi", "Leyenda de Lumi", "វីរជនឆ្នើម Lumi"),

# ---- Star map [05]
("All stars lit!", f"Toutes les étoiles brillent{NB}!", "¡Todas las estrellas encendidas!", "ផ្កាយទាំងអស់បានភ្លឺហើយ!"),
("{0} of {1} words", "{0} mots sur {1}", "{0} de {1} palabras", "{0}/{1} ពាក្យ"),
("Word {0} of {1} in this rank", "Mot {0} sur {1} de ce rang", "Palabra {0} de {1} en este rango", "ពាក្យទី {0}/{1} ក្នុងកម្រិតនេះ"),
("Play", "Jouer", "Jugar", "លេង"),
("Play {0}", "Jouer {0}", "Jugar {0}", "លេង {0}"),
("Done", "Terminé", "Hecho", "បានបញ្ចប់"),
("Solve word {0} first", "Résous d'abord le mot {0}", "Primero resuelve la palabra {0}", "សូមដោះស្រាយពាក្យទី {0} ជាមុនសិន"),

# ---- Settings [13]
("Settings", "Paramètres", "Ajustes", "ការកំណត់"),
("THEME", "THÈME", "TEMA", "រចនាប័ទ្ម"),
("SOUND & FEEL", "SON ET SENSATIONS", "SONIDO Y TACTO", "សំឡេង និងអារម្មណ៍"),
("Live background", "Fond animé", "Fondo animado", "ផ្ទៃខាងក្រោយមានចលនា"),
("New background scene", "Nouvelle scène de fond", "Nueva escena de fondo", "ទេសភាពផ្ទៃខាងក្រោយថ្មី"),
("Tap to change", "Touche pour changer", "Toca para cambiar", "ប៉ះដើម្បីប្ដូរ"),
("LANGUAGE", "LANGUE", "IDIOMA", "ភាសា"),
("Words, clues and letters change to the language you pick. Progress is kept for each language.",
 "Les mots, définitions et lettres passent dans la langue choisie. Ta progression est gardée pour chaque langue.",
 "Las palabras, pistas y letras cambian al idioma que elijas. Tu progreso se guarda en cada idioma.",
 "ពាក្យ តម្រុយ និងអក្សរ នឹងប្ដូរទៅតាមភាសាដែលអ្នកជ្រើសរើស។ វឌ្ឍនភាពត្រូវបានរក្សាទុកសម្រាប់ភាសានីមួយៗ។"),
("GAME", "JEU", "JUEGO", "ហ្គេម"),
("Reset progress", "Réinitialiser", "Reiniciar progreso", "កំណត់វឌ្ឍនភាពឡើងវិញ"),
("All languages, sparks and hints", "Toutes les langues, étincelles et indices", "Todos los idiomas, chispas y ayudas", "គ្រប់ភាសា ផ្កាភ្លើង និងជំនួយ"),
("Music, sound effects and vibration arrive with the audio pass.", "Musique, effets sonores et vibrations arrivent bientôt.", "Música, efectos de sonido y vibración llegarán pronto.", "តន្ត្រី បែបផែនសំឡេង និងការញ័រ នឹងមកដល់ឆាប់ៗនេះ។"),
("Theme: {0}", f"Thème{NB}: {{0}}", "Tema: {0}", "រចនាប័ទ្ម៖ {0}"),
("Night Sky", "Ciel nocturne", "Cielo nocturno", "មេឃពេលយប់"),
("Indigo night, amber glow", "Nuit indigo, lueur ambrée", "Noche índigo, brillo ámbar", "រាត្រីពណ៌ខៀវចាស់ ពន្លឺពណ៌លឿងទុំ"),
("Daybreak", "Aube", "Amanecer", "អរុណរះ"),
("Warm sunrise, soft clouds", "Lever de soleil, nuages doux", "Sol naciente, nubes suaves", "ថ្ងៃរះកក់ក្ដៅ ពពកទន់ៗ"),
("Aurora", "Aurore", "Aurora", "ពន្លឺប៉ូល"),
("Deep teal, mint and violet", "Bleu canard, menthe et violet", "Verde azulado, menta y violeta", "ខៀវបៃតងចាស់ បៃតងស្រាល និងស្វាយ"),
("{0} words · {1} solved", "{0} mots · {1} résolus", "{0} palabras · {1} resueltas", "{0} ពាក្យ · បានដោះស្រាយ {1}"),
("Language: {0}", f"Langue{NB}: {{0}}", "Idioma: {0}", "ភាសា៖ {0}"),
("Reset progress?", f"Réinitialiser la progression{NB}?", "¿Reiniciar el progreso?", "កំណត់វឌ្ឍនភាពឡើងវិញ?"),
("This erases solved words in every language, your sparks and hints. It can't be undone.",
 "Cela efface les mots résolus dans toutes les langues, tes étincelles et tes indices. C'est irréversible.",
 "Esto borra las palabras resueltas en todos los idiomas, tus chispas y tus ayudas. No se puede deshacer.",
 "វានឹងលុបពាក្យដែលបានដោះស្រាយក្នុងគ្រប់ភាសា ផ្កាភ្លើង និងជំនួយរបស់អ្នក។ មិនអាចត្រឡប់វិញបានទេ។"),
("Erase everything", "Tout effacer", "Borrar todo", "លុបទាំងអស់"),
("Keep my progress", "Garder ma progression", "Mantener mi progreso", "រក្សាវឌ្ឍនភាពរបស់ខ្ញុំ"),
("Progress reset", "Progression réinitialisée", "Progreso reiniciado", "បានកំណត់វឌ្ឍនភាពឡើងវិញ"),

# ---- Game [06] + Tutorial [03]
("Hint", "Indice", "Ayuda", "ជំនួយ"),
("Erase", "Effacer", "Borrar", "លុប"),
("Shuffle", "Mélanger", "Mezclar", "សាប់"),
("Check", "Vérifier", "Comprobar", "ពិនិត្យ"),
("Blue letters were revealed by a hint", "Les lettres bleues viennent d'un indice", "Las letras azules las reveló una ayuda", "អក្សរពណ៌ខៀវ ត្រូវបានបង្ហាញដោយជំនួយ"),
("CLUE · {0} LETTERS", "DÉFINITION · {0} LETTRES", "PISTA · {0} LETRAS", "តម្រុយ · {0} អក្សរ"),
("CLUE · {0} TILES", "DÉFINITION · {0} TUILES", "PISTA · {0} FICHAS", "តម្រុយ · {0} ព្យាង្គ"),
("Word {0}", "Mot {0}", "Palabra {0}", "ពាក្យទី {0}"),
("Word {0} · replay", "Mot {0} · rejeu", "Palabra {0} · repetición", "ពាក្យទី {0} · លេងឡើងវិញ"),
("Next word", "Mot suivant", "Siguiente palabra", "ពាក្យបន្ទាប់"),
("Back to star map", "Retour à la carte", "Volver al mapa", "ត្រឡប់ទៅផែនទីផ្កាយ"),
("Fill every slot first", "Remplis d'abord toutes les cases", "Primero llena todas las casillas", "សូមបំពេញគ្រប់ប្រអប់ជាមុនសិន"),
("Not quite", "Presque", "Casi", "មិនទាន់ត្រូវទេ"),
("Not quite, try again", "Pas tout à fait, réessaie", "Casi, inténtalo de nuevo", "មិនទាន់ត្រូវទេ សាកម្ដងទៀត"),
("Star lit!", f"Étoile allumée{NB}!", "¡Estrella encendida!", "ផ្កាយភ្លឺហើយ!"),
("Replay · no sparks", "Rejeu · pas d'étincelles", "Repetición · sin chispas", "លេងឡើងវិញ · គ្មានផ្កាភ្លើង"),
("+{0} sparks · streak ×{1}", "+{0} étincelles · série ×{1}", "+{0} chispas · racha ×{1}", "+{0} ផ្កាភ្លើង · ជាប់គ្នា ×{1}"),
("Solved with a hint · no sparks this time", "Résolu avec un indice · pas d'étincelles cette fois", "Resuelta con ayuda · sin chispas esta vez", "បានដោះស្រាយដោយជំនួយ · លើកនេះគ្មានផ្កាភ្លើងទេ"),
("CONSTELLATION COMPLETE", "CONSTELLATION TERMINÉE", "CONSTELACIÓN COMPLETA", "ក្រុមផ្កាយពេញលេញ"),
("All constellations lit!", f"Toutes les constellations brillent{NB}!", "¡Todas las constelaciones encendidas!", "ក្រុមផ្កាយទាំងអស់បានភ្លឺហើយ!"),
("You are now a {0}", "Te voilà {0}", "Ahora eres {0}", "ឥឡូវនេះ អ្នកជា{0}"),
("{0} complete · rank {1} of {2}", "{0} : terminé · rang {1} sur {2}", "{0} completado · rango {1} de {2}", "{0} បានបញ្ចប់ · កម្រិត {1}/{2}"),
("+{0} sparks   ·   +{1} hints", "+{0} étincelles   ·   +{1} indices", "+{0} chispas   ·   +{1} ayudas", "+{0} ផ្កាភ្លើង   ·   +{1} ជំនួយ"),
("Claim & continue", "Récupérer et continuer", "Recoger y seguir", "ទទួល ហើយបន្ត"),
("All words solved!", f"Tous les mots sont résolus{NB}!", "¡Todas las palabras resueltas!", "ពាក្យទាំងអស់ត្រូវបានដោះស្រាយហើយ!"),
("More words are coming soon.", "D'autres mots arrivent bientôt.", "Pronto habrá más palabras.", "ពាក្យថ្មីៗនឹងមកដល់ឆាប់ៗនេះ។"),
("Back to home", "Retour à l'accueil", "Volver al inicio", "ត្រឡប់ទៅទំព័រដើម"),
("Skip", "Passer", "Saltar", "រំលង"),
("Next", "Suivant", "Siguiente", "បន្ទាប់"),
("Let's play", "C'est parti", "¡A jugar!", "តោះលេង!"),
("Hi, I'm Lumi! Read the clue. It describes one word.",
 f"Salut, moi c'est Lumi{NB}! Lis la définition{NB}: elle décrit un seul mot.",
 "¡Hola, soy Lumi! Lee la pista. Describe una palabra.",
 "សួស្ដី ខ្ញុំឈ្មោះ Lumi! សូមអានតម្រុយ។ វាពិពណ៌នាអំពីពាក្យមួយ។"),
("Tap letters to fill the slots. Tap a slot to send its letter back. The glowing tile is a good start!",
 f"Touche les lettres pour remplir les cases. Touche une case pour renvoyer sa lettre. La tuile qui brille est un bon début{NB}!",
 "Toca las letras para llenar las casillas. Toca una casilla para devolver su letra. ¡La ficha que brilla es un buen comienzo!",
 "ប៉ះអក្សរ ដើម្បីបំពេញប្រអប់។ ប៉ះប្រអប់ ដើម្បីដកអក្សរចេញវិញ។ ប្លុកដែលភ្លឺ គឺជាចំណុចចាប់ផ្ដើមដ៏ល្អ!"),
("Stuck? Hints reveal letters or clear wrong ones. You get 5 free hints every day.",
 f"Bloqué{NB}? Les indices révèlent des lettres ou retirent les mauvaises. Tu as 5 indices gratuits par jour.",
 "¿Atascado? Las ayudas revelan letras o quitan las incorrectas. Tienes 5 ayudas gratis cada día.",
 "ជាប់គាំងមែនទេ? ជំនួយអាចបង្ហាញអក្សរ ឬសម្អាតអក្សរខុស។ អ្នកទទួលបានជំនួយឥតគិតថ្លៃ 5 រៀងរាល់ថ្ងៃ។"),

# ---- Hints sheet [07] + Out of hints [10]
("Need a hand?", f"Un coup de pouce{NB}?", "¿Te echo una mano?", "ត្រូវការជំនួយទេ?"),
("Reveal a letter", "Révéler une lettre", "Revelar una letra", "បង្ហាញអក្សរមួយ"),
("Puts one correct letter in place", "Place une bonne lettre", "Coloca una letra correcta", "ដាក់អក្សរត្រឹមត្រូវមួយនៅកន្លែងរបស់វា"),
("Clear wrong letters", "Retirer les mauvaises lettres", "Quitar letras incorrectas", "សម្អាតអក្សរខុស"),
("Removes letters not in the word", "Enlève les lettres absentes du mot", "Quita las letras que no están en la palabra", "ដកអក្សរដែលមិនមានក្នុងពាក្យចេញ"),
("Already used on this word", "Déjà utilisé sur ce mot", "Ya usada en esta palabra", "បានប្រើលើពាក្យនេះរួចហើយ"),
("Solve this word", "Résoudre ce mot", "Resolver esta palabra", "ដោះស្រាយពាក្យនេះ"),
("Uses 2 hints · no sparks for this word", "Utilise 2 indices · pas d'étincelles pour ce mot", "Usa 2 ayudas · sin chispas en esta palabra", "ប្រើជំនួយ 2 · គ្មានផ្កាភ្លើងសម្រាប់ពាក្យនេះ"),
("Free", "Gratuit", "Gratis", "ឥតគិតថ្លៃ"),
("{0} free", "{0} gratuits", "{0} gratis", "ជំនួយ {0}"),
("{0} sparks", "{0} étincelles", "{0} chispas", "{0} ផ្កាភ្លើង"),
("Editor demo · unlimited free hints", "Démo éditeur · indices illimités", "Demo del editor · ayudas ilimitadas", "សាកល្បងក្នុង Editor · ជំនួយគ្មានដែនកំណត់"),
("{0} of {1} free hints left today", "Encore {0} indices gratuits sur {1} aujourd'hui", "Te quedan {0} de {1} ayudas gratis hoy", "នៅសល់ជំនួយឥតគិតថ្លៃ {0}/{1} សម្រាប់ថ្ងៃនេះ"),
("+{0} extra", "+{0} en plus", "+{0} extra", "+{0} បន្ថែម"),
("You have {0:N0} sparks", "Tu as {0:N0} étincelles", "Tienes {0:N0} chispas", "អ្នកមានផ្កាភ្លើង {0:N0}"),
("No wrong letters to clear", "Aucune mauvaise lettre à retirer", "No hay letras incorrectas", "គ្មានអក្សរខុសត្រូវសម្អាតទេ"),
("Nothing left to reveal", "Plus rien à révéler", "No queda nada por revelar", "គ្មានអ្វីត្រូវបង្ហាញទៀតទេ"),
("Out of hints", "Plus d'indices", "Sin ayudas", "អស់ជំនួយហើយ"),
("You've used today's {0} free hints.", "Tu as utilisé tes {0} indices gratuits du jour.", "Ya usaste tus {0} ayudas gratis de hoy.", "អ្នកបានប្រើជំនួយឥតគិតថ្លៃ {0} សម្រាប់ថ្ងៃនេះអស់ហើយ។"),
("Buy 1 hint for {0} sparks", "1 indice contre {0} étincelles", "1 ayuda por {0} chispas", "ប្ដូរជំនួយ 1 ដោយផ្កាភ្លើង {0}"),
("Solve more words to earn sparks", "Résous des mots pour gagner des étincelles", "Resuelve más palabras para ganar chispas", "ដោះស្រាយពាក្យបន្ថែម ដើម្បីទទួលបានផ្កាភ្លើង"),
("Solve more words to earn sparks ({0:N0} / {1})", "Résous des mots pour gagner des étincelles ({0:N0} / {1})", "Resuelve más palabras para ganar chispas ({0:N0} / {1})", "ដោះស្រាយពាក្យបន្ថែម ដើម្បីទទួលបានផ្កាភ្លើង ({0:N0} / {1})"),
("New free hints in {0:00}:{1:00}:{2:00}", "Nouveaux indices gratuits dans {0:00}:{1:00}:{2:00}", "Nuevas ayudas gratis en {0:00}:{1:00}:{2:00}", "ជំនួយឥតគិតថ្លៃថ្មីក្នុងរយៈពេល {0:00}:{1:00}:{2:00}"),
("Not now", "Plus tard", "Ahora no", "ពេលក្រោយ"),
("+1 hint", "+1 indice", "+1 ayuda", "+1 ជំនួយ"),

# ---- Pause [15]
("Paused", "Pause", "Pausa", "បានផ្អាក"),
("Your letters are saved. Hints you used stay used.", "Tes lettres sont sauvegardées. Les indices utilisés restent utilisés.", "Tus letras están guardadas. Las ayudas usadas siguen usadas.", "អក្សររបស់អ្នកត្រូវបានរក្សាទុក។ ជំនួយដែលបានប្រើ នៅតែរាប់ថាបានប្រើ។"),
("Your letters on word {0} are saved. Hints you used stay used.", "Tes lettres du mot {0} sont sauvegardées. Les indices utilisés restent utilisés.", "Tus letras de la palabra {0} están guardadas. Las ayudas usadas siguen usadas.", "អក្សររបស់អ្នកលើពាក្យទី {0} ត្រូវបានរក្សាទុក។ ជំនួយដែលបានប្រើ នៅតែរាប់ថាបានប្រើ។"),
("Resume", "Reprendre", "Continuar", "បន្ត"),
("Quit to star map", "Retour à la carte", "Volver al mapa", "ចេញទៅផែនទីផ្កាយ"),
("Quit to home", "Retour à l'accueil", "Volver al inicio", "ចេញទៅទំព័រដើម"),
("Music on", f"Musique{NB}: oui", "Música: sí", "តន្ត្រី៖ បើក"),
("Music off", f"Musique{NB}: non", "Música: no", "តន្ត្រី៖ បិទ"),
("Sound on", f"Son{NB}: oui", "Sonido: sí", "សំឡេង៖ បើក"),
("Sound off", f"Son{NB}: non", "Sonido: no", "សំឡេង៖ បិទ"),
]

# Extra rows contributed by parallel features (Shop / Daily gift / Trophies / Credits / Settings toggles) are appended
# from extra_rows.py when present.
try:
    sys.path.insert(0, __file__.rsplit("/", 1)[0])
    from extra_rows import EXTRA_ROWS
    ROWS += EXTRA_ROWS
except ImportError:
    pass

def main(out):
    seen, entries = set(), []
    for r in ROWS:
        assert len(r) == 4 and all(r), r
        en = r[0]
        if en in seen: raise SystemExit("duplicate key: " + en)
        seen.add(en)
        # every {n} placeholder in English must survive in each translation
        import re
        ph = sorted(set(re.findall(r"\{\d+(?::[^}]*)?\}", en)))
        for t in r[1:]:
            if sorted(set(re.findall(r"\{\d+(?::[^}]*)?\}", t))) != ph: raise SystemExit(f"placeholder mismatch: {en!r} -> {t!r}")
        entries.append({"en": r[0], "fr": r[1], "es": r[2], "km": r[3]})
    with open(out, "w", encoding="utf-8") as f:
        json.dump({"entries": entries}, f, ensure_ascii=False, indent=1)
        f.write("\n")
    print(f"{len(entries)} entries -> {out}")

if __name__ == "__main__":
    main(sys.argv[1])
