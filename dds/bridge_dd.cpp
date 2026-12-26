// Appens grænseflade mod DDS (double dummy). Bygges til WebAssembly med build.sh.
//
// Konventioner (DDS'): hånd 0=N 1=Ø 2=S 3=V; kulør 0=♠ 1=♥ 2=♦ 3=♣; trumf 4=UT;
// en kortmængde er en bitmaske med bit r sat for værdien r (2..14).

#include <api/dds_c_api.h>
#include <emscripten.h>

namespace {

auto context() -> DDS_C_SOLVER_CTX
{
    // Lille transpositionstabel: telefoner har begrænset hukommelse.
    static DDS_C_SOLVER_CTX ctx = dds_c_create_solvercontext(0, 20, 30);
    return ctx;
}

}  // namespace

extern "C" {

// cards[16] = hånd*4 + kulør. out[20] = stik for spilfører, trumf*4 + spilfører.
EMSCRIPTEN_KEEPALIVE int dd_table(const unsigned* cards, int* out)
{
    DdTableDeal deal{};
    for (int i = 0; i < 16; ++i) deal.cards[i / 4][i % 4] = cards[i];

    DdTableResults result{};
    const int rc = dds_c_calc_dd_table(context(), &deal, &result);
    if (rc != 1) return rc;

    for (int i = 0; i < 20; ++i) out[i] = result.res_table[i / 4][i % 4];
    return 1;
}

// Alle lovlige kort for den der har tur, med det antal stik (af de resterende,
// inkl. det igangværende) hans side får ved bedst muligt spil fra begge sider.
// trick = de 0-3 kort i det igangværende stik som (kulør, værdi).
// out[0] = antal, derefter tripler (kulør, værdi, stik).
EMSCRIPTEN_KEEPALIVE int dd_solve(int trump, int first, const int* trick,
                                  int trickCards, const unsigned* cards, int* out)
{
    Deal deal{};
    deal.trump = trump;
    deal.first = first;
    for (int i = 0; i < trickCards; ++i) {
        deal.currentTrickSuit[i] = trick[2 * i];
        deal.currentTrickRank[i] = trick[2 * i + 1];
    }
    for (int i = 0; i < 16; ++i) deal.remainCards[i / 4][i % 4] = cards[i];

    FutureTricks fut{};
    const int rc = dds_c_solve_board(context(), &deal, -1, 3, 1, &fut);
    if (rc != 1) return rc;

    int n = 0;
    auto add = [&](int suit, int rank, int score) {
        out[1 + 3 * n] = suit;
        out[2 + 3 * n] = rank;
        out[3 + 3 * n] = score;
        ++n;
    };
    // DDS samler ligeværdige kort: det højeste står i rank, resten i equals.
    for (int i = 0; i < fut.cards && n < 13; ++i) {
        add(fut.suit[i], fut.rank[i], fut.score[i]);
        for (int r = fut.rank[i] - 1; r >= 2 && n < 13; --r)
            if (fut.equals[i] & (1 << r)) add(fut.suit[i], r, fut.score[i]);
    }
    out[0] = n;
    return 1;
}

// Spilførerens stik i én trumf, spillet fra start. Returnerer < 0 ved fejl.
EMSCRIPTEN_KEEPALIVE int dd_tricks(int trump, int declarer, const unsigned* cards)
{
    Deal deal{};
    deal.trump = trump;
    deal.first = (declarer + 1) % 4;
    for (int i = 0; i < 16; ++i) deal.remainCards[i / 4][i % 4] = cards[i];

    int perHand = 0;
    for (int s = 0; s < 4; ++s) perHand += __builtin_popcount(cards[s]);

    FutureTricks fut{};
    const int rc = dds_c_solve_board(context(), &deal, -1, 1, 1, &fut);
    if (rc != 1) return rc < 0 ? rc : -1;
    return perHand - fut.score[0];
}

// Par set fra nord/syd. table som fra dd_table; vulnerable: 0=ingen 1=alle 2=N/S 3=Ø/V.
// out = [score, antal, derefter (trin, farve, pladser, understik, overstik) pr. kontrakt];
// farve: 0=UT 1=♠ 2=♥ 3=♦ 4=♣; pladser: 0=N 1=Ø 2=S 3=V 4=NS 5=ØV.
EMSCRIPTEN_KEEPALIVE int dd_par(const int* table, int dealer, int vulnerable, int* out)
{
    DdTableResults result{};
    for (int i = 0; i < 20; ++i) result.res_table[i / 4][i % 4] = table[i];

    ParResultsMaster par{};
    const int rc = DealerParBin(&result, &par, dealer, vulnerable);
    if (rc != 1) return rc;

    out[0] = par.score;
    out[1] = par.number;
    for (int i = 0; i < par.number && i < 10; ++i) {
        const auto& c = par.contracts[i];
        int* k = out + 2 + 5 * i;
        k[0] = c.level;
        k[1] = c.denom;
        k[2] = c.seats;
        k[3] = c.under_tricks;
        k[4] = c.over_tricks;
    }
    return 1;
}

}  // extern "C"
