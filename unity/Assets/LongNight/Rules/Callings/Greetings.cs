#nullable enable
namespace LongNight.Rules
{
    /// <summary>What people in the world say when they first meet each calling.</summary>
    public static class Greetings
    {
        /// <summary>Null when this person has nothing particular to say to that calling.</summary>
        public static string? For(string person, CallingId calling)
        {
            switch (person)
            {
                case "warden_captain":
                    switch (calling)
                    {
                        case CallingId.Soldier: return "You did as you were ordered. I gave the order. If one of us has to carry it, let it be me.";
                        case CallingId.Merchant: return "Your name is on the contract. I would have come looking for you, if you had not come here first.";
                        case CallingId.Farmer: return "Low Aske? We stopped patrolling that far out. I am sorry. We should have said so.";
                        case CallingId.Cook: return "You fed them, the night before. I remember. It was the last time I saw anyone in this city laugh.";
                        case CallingId.Professor: return "You wrote to me about the girl. Four letters. I read every one of them, and I had nothing to put in an answer.";
                        case CallingId.Veteran: return "You have my boots on. I will not ask. Watch the shoulder and not the blade: you told me that every morning for two years. Come back, and tell me again.";
                        default: return null;
                    }
                case "innkeep":
                    switch (calling)
                    {
                        case CallingId.Cook: return "Your apron is still on the hook. The new one burns the barley. Bring the boy home and I will burn hers.";
                        case CallingId.Merchant: return "Corvin’s partner. Your coin is good here. I will not say more than that.";
                        case CallingId.Soldier: return "Tam drank at that end. I still pour one, some nights. It is always gone by morning.";
                        case CallingId.Professor: return "The wide chair is free, Professor, and there is cheese. Linnet sat across from you there and corrected your Latin. I will leave hers where it is.";
                        case CallingId.Veteran: return "Sergeant. A cup with a handle, as always, and I will cut the bread for you. Keep the hook off my counter. Last time it took the counter.";
                        default: return null;
                    }
                case "apothecary":
                    switch (calling)
                    {
                        case CallingId.Farmer: return "You have earth under your nails, so you will know yarrow from hemlock. Bring me what you find. The road grows better than my garden.";
                        case CallingId.Cook: return "Garlic, salt, a hot bowl. Half my trade is only your trade with longer words.";
                        case CallingId.Professor: return "You marked my first herbal, Professor, most of it in red. Pick what the road grows, and tell me again that I dry it too fast.";
                        case CallingId.Veteran: return "Does it still ache, the hand? It will, before rain, and before worse than rain. I would listen to it. I have paid good coin for poorer almanacs.";
                        default: return null;
                    }
                case "smith":
                    switch (calling)
                    {
                        case CallingId.Soldier: return "Gave back the badge and kept the bow. Good. Badges never stopped a hound.";
                        case CallingId.Merchant: return "I know that look. You are about to tell me my own prices.";
                        case CallingId.Professor: return "You want an edge on that trowel? Give it here. Out there you may have to dig faster than you are used to.";
                        case CallingId.Veteran: return "How does she draw? Oil the drum after rain, and never stand in the loop. And if it takes hold of something that is too big to come to you, then you will be going to it. I did tell you.";
                        default: return null;
                    }
                case "prior":
                    switch (calling)
                    {
                        case CallingId.Merchant: return "He speaks of you. Not with anger. I thought you would want to know that before you went in.";
                        case CallingId.Soldier: return "There is a man who stands at our gate each night and asks to be let in. We have not. Do you know his name?";
                        case CallingId.Farmer: return "The field rolls. Yes. Sit first. You will want to be sitting.";
                        case CallingId.Cook: return "He has eaten nothing since he came. He asks whether you have brought the barley.";
                        case CallingId.Professor: return "There is a flower on our north wall that opens after dark. A girl drew it before we could stop her. Come in. Please do not let it see your shadow.";
                        case CallingId.Veteran: return "One of our brothers left a foot on the pass. He says that the cold comes into it from somewhere else. Sit down by the fire, Sergeant. Nobody here will ask you to lift anything.";
                        default: return null;
                    }
                default: return null;
            }
        }
    }
}
