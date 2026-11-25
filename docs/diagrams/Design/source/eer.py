import sys; sys.path.insert(0,'.')
from umldraw import draw
c1,c2,c3,c4,c5=140,530,920,1310,1700
r1,r2,r3,r4=130,480,800,1050
C={"TournamentRound":(c1,r1),"Tournament":(c2,r1),"Format":(c3,r1),"Game":(c4,r1),"Card":(c5,r1),
   "TournamentMatch":(c1,r2),"TournamentRegistration":(c2,r2),"Deck":(c3,r2),"DeckEntry":(c4,r2),"TradeListing":(c5,r2),
   "User":(c3,r3),"TradeItem":(c4,r3),"Trade":(c4,r4)}
cls={"Game":["name {PK}"],
 "Format":["name {PK}","deckSize","maxCopies","maxAceSpec","legalMarks [1..*]"],
 "Card":["code {PK}","name","supertype","subtypes [1..*]","regulationMark","setCode","number"],
 "User":["username {UNIQUE}","email {UNIQUE}","passwordHash","role","createdAt"],
 "Deck":["name","createdAt"],
 "DeckEntry":["quantity"],
 "Tournament":["name","startTime","maxPlayers","status","createdAt"],
 "TournamentRegistration":["registeredAt","wins","losses","draws","withdrawn"],
 "TournamentRound":["roundNumber","status"],
 "TournamentMatch":["tableNumber","player1Wins","player2Wins","status"],
 "TradeListing":["quantity","status","createdAt"],
 "Trade":["status","offererConfirmed","receiverConfirmed","createdAt","completedAt"],
 "TradeItem":["quantity"]}
E=[["Format","Game","belongs to","0..*","1"],
   ["Card","Game","belongs to","0..*","1",{"side":-1}],
   ["Deck","Format","follows","0..*","1"],
   ["Tournament","Format","is played in","0..*","1"],
   ["User","Deck","builds","1","0..*",{"comp":True}],
   ["Deck","DeckEntry","contains","1","1..*",{"comp":True}],
   ["DeckEntry","Card","is for","0..*","1"],
   ["User","Tournament","organizes","1","0..*",{"ao":[-80,0],"bo":[20,0],"t":0.72,"ms":1,"md":34}],
   ["User","Tournament","wins","0..1","0..*",{"ao":[-30,0],"bo":[80,0],"t":0.45,"side":-1,"ms":-1}],
   ["Tournament","TournamentRegistration","has","1","0..*",{"comp":True}],
   ["Deck","TournamentRegistration","is used in","1","0..*"],
   ["User","TournamentRegistration","has","1","0..*",{"side":-1,"ms":-1,"md":48}],
   ["Tournament","TournamentRound","is divided into","1","1..*",{"comp":True,"side":-1,"ms":1,"md":40}],
   ["TournamentRound","TournamentMatch","contains","1","1..*",{"comp":True}],
   ["User","TournamentMatch","plays","1..2","0..*",{"ao":[0,-30],"bo":[0,-10],"t":0.5,"msa":-1,"md":40}],
   ["User","TournamentMatch","wins","0..1","0..*",{"ao":[0,30],"bo":[0,40],"t":0.5,"side":-1,"ms":-1}],
   ["User","TradeListing","creates","1","0..*",{"comp":True}],
   ["TradeListing","Card","offers","0..*","1"],
   ["User","Trade","offers","1","0..*",{"ao":[20,0],"bo":[-60,0],"t":0.5}],
   ["User","Trade","receives","1","0..*",{"ao":[60,0],"bo":[-10,0],"t":0.5,"side":-1,"ms":-1}],
   ["Trade","TradeItem","contains","1","2..*",{"comp":True}],
   ["TradeItem","Card","is for","0..*","1",{"t":0.6}],
   ["User","TradeItem","gives","1","0..*"],
   ["TradeListing","TradeItem","is traded in","0..1","0..*",{"side":-1,"ao":[50,0],"bo":[30,0],"msa":-1,"md":30}]]
W={"TournamentRegistration":235,"TournamentMatch":215,"TournamentRound":215}
draw(cls,C,E,'eer.svg',W=215,FW=1840,FH=1170,widths=W,prefix='')
