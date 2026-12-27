import type { CustomerPage, Manager } from 'interfaces/people';
import type { Schemas } from 'libs/api/schemas';

export const toCustomerPage = (dto: Schemas['CustomerSummaryPageDto']): CustomerPage => ({
  totalCount: dto.totalCount,
  totalPages: dto.totalPages,
  items: dto.items.map((item) => ({
    customerId: item.customerId,
    status: item.status,
    fullName: item.fullName,
    email: item.email,
    phone: item.phone ?? null,
    countryId: item.countryId ?? null,
    languageCode: item.languageCode,
    contracts: item.contracts.map((contract) => ({
      contractNumber: contract.contractNumber,
      isActive: contract.status === 'Active',
      municipalityName: contract.municipalityName ?? null,
      orders: contract.ordersQuantity,
      openOrders: contract.openOrdersQuantity,
    })),
  })),
});

const statusOf = (dto: Schemas['StaffMemberDto']): Manager['status'] => {
  if (!dto.isActive) {
    return 'Inactive';
  }
  return dto.isInvitationPending ? 'Invited' : 'Active';
};

export const toManagers = (dtos: Schemas['StaffMemberDto'][]): Manager[] =>
  dtos.map((dto) => ({
    userId: dto.userId,
    fullName: dto.fullName,
    email: dto.email,
    role: dto.role,
    status: statusOf(dto),
    pickupPoint: dto.pickupPointId
      ? { id: dto.pickupPointId, name: dto.pickupPointName ?? '' }
      : null,
    isTwoFactorEnabled: dto.isTwoFactorEnabled,
    lastLoginAt: dto.lastLoginAt ?? null,
  }));
