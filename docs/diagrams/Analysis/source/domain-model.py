import sys; sys.path.insert(0, '.')
from umldraw import draw
C = {"Admin": (160, 110), "Tournament": (560, 110), "Format": (960, 110),
     "Round": (160, 360), "Player": (560, 360), "Deck": (960, 360), "Card": (1340, 360),
     "Match": (160, 610), "Trade": (560, 610), "Trade Listing": (960, 610)}
cls = {"Admin": ["name"], "Tournament": ["name", "start time", "max players", "status"],
       "Format": ["name", "deck size", "max copies"], "Round": ["number"],
       "Player": ["name", "email"], "Deck": ["name"], "Card": ["name", "regulation mark"],
       "Match": ["table number", "result"], "Trade": ["status"], "Trade Listing": ["quantity"]}
E = [
 ["Admin", "Tournament", "Organizes", "1", "0..*", {}],
 ["Tournament", "Format", "Is played in", "0..*", "1", {}],
 ["Tournament", "Round", "Is divided into", "1", "0..*", {"side": -1}],
 ["Round", "Match", "Contains", "1", "1..*", {}],
 ["Player", "Tournament", "Registers for", "0..*", "0..*", {}],
 ["Player", "Match", "Plays", "1..2", "0..*", {"side": -1, "msa": -1, "md": 30}],
 ["Player", "Deck", "Builds", "1", "0..*", {}],
 ["Deck", "Format", "Follows", "0..*", "1", {}],
 ["Deck", "Card", "Contains", "0..*", "1..*", {}],
 ["Player", "Trade", "Takes part in", "2", "0..*", {}],
 ["Player", "Trade Listing", "Publishes", "1", "0..*", {"msb": -1, "md": 30}],
 ["Trade", "Trade Listing", "Is made for", "0..*", "1", {}],
 ["Trade Listing", "Card", "Offers", "0..*", "1", {"side": -1, "msa": -1, "md": 30}],
]
draw(cls, C, E, 'domain-model.svg', W=230, FW=1500, FH=690, frame='pkg', prefix='')
